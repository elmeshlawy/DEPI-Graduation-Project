using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AdminUserService : IAdminUserService
    {
        private readonly IUnitOfWork _uow;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public AdminUserService(
            IUnitOfWork uow,
            IAuditService auditService,
            IIdentityBridge identityBridge,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _auditService = auditService;
            _identityBridge = identityBridge;
            _timeProvider = timeProvider;
        }

        public async Task<Result<PagedResult<AdminUserListItemDto>>> GetUsersAsync(
            Guid adminId,
            AdminUsersFilterDto filter,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<PagedResult<AdminUserListItemDto>>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var q = _uow.Repository<ApplicationUser>().Query(track: false);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim();
                q = q.Where(u => (u.FullName != null && EF.Functions.Like(u.FullName, $"%{term}%")) ||
                                 (u.Email != null && EF.Functions.Like(u.Email, $"%{term}%")) ||
                                 (u.PhoneNumber != null && EF.Functions.Like(u.PhoneNumber, $"%{term}%")));
            }

            var statusFilter = filter.Status?.Trim().ToLowerInvariant() ?? "all";
            if (statusFilter == "active")
            {
                q = q.Where(u => !u.IsBlocked);
            }
            else if (statusFilter == "blocked")
            {
                q = q.Where(u => u.IsBlocked);
            }

            var totalCount = await q.CountAsync(ct);

            var page = Math.Max(1, filter.Page);
            var pageSize = filter.PageSize <= 0 ? 15 : filter.PageSize;

            var users = await q.OrderByDescending(u => u.CreatedAt)
                               .Skip((page - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync(ct);

            if (users.Count == 0)
            {
                return Result<PagedResult<AdminUserListItemDto>>.Ok(
                    new PagedResult<AdminUserListItemDto>(new List<AdminUserListItemDto>(), totalCount, page, pageSize));
            }

            var userIds = users.Select(u => u.Id).ToList();

            // Aggregated statistics for the page items
            var activeListingsCounts = await _uow.Listings.Query(false)
                .Where(l => userIds.Contains(l.OwnerId) && l.Status == ListingStatus.Active && !l.IsDeleted)
                .GroupBy(l => l.OwnerId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count, ct);

            var ordersCounts = await _uow.Orders.Query(false)
                .Where(o => o.OrderParties.Any(p => userIds.Contains(p.UserId)))
                .SelectMany(o => o.OrderParties.Where(p => userIds.Contains(p.UserId)).Select(p => p.UserId))
                .GroupBy(uid => uid)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count, ct);

            var ratingStats = await _uow.Reviews.Query(false)
                .Where(r => userIds.Contains(r.ReviewedUserId))
                .GroupBy(r => r.ReviewedUserId)
                .Select(g => new { UserId = g.Key, Avg = Math.Round((decimal)g.Average(r => r.Rating), 1) })
                .ToDictionaryAsync(x => x.UserId, x => x.Avg, ct);

            var items = new List<AdminUserListItemDto>(users.Count);
            foreach (var u in users)
            {
                var isAdmin = await _identityBridge.IsAdminAsync(u.Id);
                items.Add(new AdminUserListItemDto
                {
                    Id = u.Id,
                    FullName = u.FullName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    PhoneNumber = u.PhoneNumber,
                    AvatarPath = u.AvatarPath,
                    IsBlocked = u.IsBlocked,
                    IsAdmin = isAdmin,
                    CreatedAt = u.CreatedAt,
                    ActiveListingsCount = activeListingsCounts.GetValueOrDefault(u.Id, 0),
                    OrdersCount = ordersCounts.GetValueOrDefault(u.Id, 0),
                    RatingAverage = ratingStats.GetValueOrDefault(u.Id, 5.0m)
                });
            }

            return Result<PagedResult<AdminUserListItemDto>>.Ok(
                new PagedResult<AdminUserListItemDto>(items, totalCount, page, pageSize));
        }

        public async Task<Result> BlockUserAsync(Guid adminId, BlockUserDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (dto.UserId == adminId)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "You cannot block your own administrator account.");
            }

            if (await _identityBridge.IsAdminAsync(dto.UserId))
            {
                return Result.Fail(ErrorCode.Forbidden, "Cannot block another administrator account.");
            }

            var user = await _uow.Repository<ApplicationUser>().GetByIdAsync(dto.UserId, ct);
            if (user == null)
            {
                return Result.Fail(ErrorCode.NotFound, "User not found.");
            }

            if (user.IsBlocked)
            {
                return Result.Fail(ErrorCode.Conflict, "User is already blocked.");
            }

            user.IsBlocked = true;

            // Invalidate user active authentication sessions
            await _identityBridge.InvalidateSessionsAsync(dto.UserId);

            // Audit record
            var reason = string.IsNullOrWhiteSpace(dto.Reason) ? "Account suspended by administrator" : dto.Reason.Trim();
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "BlockUser",
                EntityType = "User",
                EntityId = dto.UserId.ToString(),
                OldValue = "IsBlocked: false",
                NewValue = "IsBlocked: true",
                Reason = reason,
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> UnblockUserAsync(Guid adminId, Guid userId, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var user = await _uow.Repository<ApplicationUser>().GetByIdAsync(userId, ct);
            if (user == null)
            {
                return Result.Fail(ErrorCode.NotFound, "User not found.");
            }

            if (!user.IsBlocked)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "User is not currently blocked.");
            }

            user.IsBlocked = false;

            // Audit record
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "UnblockUser",
                EntityType = "User",
                EntityId = userId.ToString(),
                OldValue = "IsBlocked: true",
                NewValue = "IsBlocked: false",
                Reason = "Account unblocked by administrator",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }
    }
}
