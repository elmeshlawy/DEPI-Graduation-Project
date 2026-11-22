using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AdminListingService : IAdminListingService
    {
        private readonly IUnitOfWork _uow;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public AdminListingService(
            IUnitOfWork uow,
            IAuditService auditService,
            IIdentityBridge identityBridge,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _auditService = auditService;
            _identityBridge = identityBridge;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<PagedResult<AdminListingListItemDto>>> GetListingsAsync(
            Guid adminId,
            AdminListingFilterDto filter,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<PagedResult<AdminListingListItemDto>>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var page = Math.Max(1, filter.Page);
            var pageSize = filter.PageSize <= 0 ? 15 : filter.PageSize;

            var (listings, totalCount) = await _uow.Listings.GetAdminListingsPagedAsync(
                filter.Search,
                filter.CategoryId,
                filter.Status,
                filter.ListingType,
                page,
                pageSize,
                filter.Governorate,
                filter.OwnerId,
                ct);

            if (listings.Count == 0)
            {
                return Result<PagedResult<AdminListingListItemDto>>.Ok(
                    new PagedResult<AdminListingListItemDto>(new List<AdminListingListItemDto>(), totalCount, page, pageSize));
            }

            var listingIds = listings.Select(l => l.Id).ToList();

            var openOrdersCounts = await _uow.Orders.Query(false)
                .Where(o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled &&
                            o.OrderItems.Any(oi => listingIds.Contains(oi.ListingId)))
                .SelectMany(o => o.OrderItems.Where(oi => listingIds.Contains(oi.ListingId)).Select(oi => oi.ListingId))
                .GroupBy(id => id)
                .Select(g => new { ListingId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ListingId, x => x.Count, ct);

            var items = listings.Select(l => new AdminListingListItemDto
            {
                Id = l.Id,
                Title = l.Title,
                ImagePath = l.ListingImages.OrderBy(i => i.SortOrder).FirstOrDefault()?.ImagePath,
                CategoryName = l.Category?.Name ?? string.Empty,
                ListingType = l.ListingType,
                Condition = l.Condition,
                Price = l.Price,
                Governorate = l.Governorate,
                OwnerName = l.Owner?.FullName ?? string.Empty,
                OwnerEmail = l.Owner?.Email ?? string.Empty,
                Status = l.Status,
                IsDeleted = l.IsDeleted,
                CreatedAt = l.CreatedAt,
                OpenOrdersCount = openOrdersCounts.GetValueOrDefault(l.Id, 0)
            }).ToList();

            return Result<PagedResult<AdminListingListItemDto>>.Ok(
                new PagedResult<AdminListingListItemDto>(items, totalCount, page, pageSize));
        }

        public async Task<Result> DeactivateListingAsync(
            Guid adminId,
            AdminListingActionDto dto,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (string.IsNullOrWhiteSpace(dto.Reason))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please provide a reason for deactivating the listing.");
            }

            var listing = await _uow.Listings.Query(track: true)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Id == dto.ListingId, ct);

            if (listing == null || listing.IsDeleted)
            {
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");
            }

            if (listing.Status == ListingStatus.Reserved ||
                listing.Status == ListingStatus.Sold ||
                listing.Status == ListingStatus.Swapped)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot deactivate a listing with status '{listing.Status}'.");
            }

            if (listing.Status == ListingStatus.Inactive)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Listing is already inactive.");
            }

            var oldStatus = listing.Status.ToString();
            listing.Status = ListingStatus.Inactive;

            // Notify listing owner
            _notificationService.Create(
                listing.OwnerId,
                NotificationType.ListingDeactivated,
                "Listing Deactivated",
                $"Your listing '{listing.Title}' has been deactivated by an administrator. Reason: {dto.Reason.Trim()}",
                $"/Listings/Details/{listing.Id}",
                listing.Id,
                "Listing");

            // Audit record
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "DeactivateListing",
                EntityType = "Listing",
                EntityId = listing.Id.ToString(),
                OldValue = $"Status: {oldStatus}",
                NewValue = "Status: Inactive",
                Reason = dto.Reason.Trim(),
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> ReactivateListingAsync(
            Guid adminId,
            AdminListingActionDto dto,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var listing = await _uow.Listings.Query(track: true)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Id == dto.ListingId, ct);

            if (listing == null || listing.IsDeleted)
            {
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");
            }

            if (listing.Status != ListingStatus.Inactive)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Only inactive listings can be reactivated. Current status is '{listing.Status}'.");
            }

            listing.Status = ListingStatus.Active;

            // Notify listing owner
            _notificationService.Create(
                listing.OwnerId,
                NotificationType.OrderStatusChanged,
                "Listing Reactivated",
                $"Your listing '{listing.Title}' has been reactivated by an administrator and is now visible in the marketplace.",
                $"/Listings/Details/{listing.Id}",
                listing.Id,
                "Listing");

            var reason = string.IsNullOrWhiteSpace(dto.Reason) ? "Reactivated by administrator" : dto.Reason.Trim();
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "ReactivateListing",
                EntityType = "Listing",
                EntityId = listing.Id.ToString(),
                OldValue = "Status: Inactive",
                NewValue = "Status: Active",
                Reason = reason,
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> RemoveListingAsync(
            Guid adminId,
            AdminListingActionDto dto,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (string.IsNullOrWhiteSpace(dto.Reason))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please provide a reason for removing the listing.");
            }

            var listing = await _uow.Listings.Query(track: true)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Id == dto.ListingId, ct);

            if (listing == null || listing.IsDeleted)
            {
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");
            }

            if (listing.Status == ListingStatus.Reserved)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Cannot remove a listing that is currently reserved in an order.");
            }

            if (await _uow.Orders.HasActiveOrderForListingAsync(listing.Id, ct))
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Cannot remove a listing that has an active order.");
            }

            await _uow.BeginTransactionAsync(ct);
            try
            {
                listing.IsDeleted = true;

                // Close all pending proposals involving this listing
                var pendingProposals = await _uow.SwapProposals
                    .Query(track: true)
                    .Include(p => p.TargetListing)
                    .Include(p => p.OfferedListing)
                    .Where(p => (p.TargetListingId == dto.ListingId || p.OfferedListingId == dto.ListingId) &&
                                p.Status == ProposalStatus.Pending)
                    .ToListAsync(ct);

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                foreach (var proposal in pendingProposals)
                {
                    proposal.Status = ProposalStatus.Closed;
                    proposal.RespondedAt = now;
                    proposal.ResponseReason = "Listing was removed by administrator.";

                    var notifiedUserId = proposal.TargetListingId == dto.ListingId
                        ? proposal.ProposerId
                        : (proposal.TargetListing?.OwnerId ?? proposal.ProposerId);

                    _notificationService.Create(
                        notifiedUserId,
                        NotificationType.ProposalClosed,
                        "Swap Proposal Closed",
                        $"A swap proposal involving '{listing.Title}' has been closed because the listing was removed by administration.",
                        relatedEntityId: proposal.Id,
                        relatedEntityType: "SwapProposal");
                }

                // Notify listing owner
                _notificationService.Create(
                    listing.OwnerId,
                    NotificationType.ListingDeactivated,
                    "Listing Removed",
                    $"Your listing '{listing.Title}' has been removed by an administrator. Reason: {dto.Reason.Trim()}",
                    relatedEntityId: listing.Id,
                    relatedEntityType: "Listing");

                // Audit record
                await _auditService.LogActionAsync(new CreateAuditLogDto
                {
                    Action = "RemoveListing",
                    EntityType = "Listing",
                    EntityId = listing.Id.ToString(),
                    OldValue = "IsDeleted: false",
                    NewValue = "IsDeleted: true",
                    Reason = dto.Reason.Trim(),
                    AdminUserId = adminId
                }, ct);

                await _uow.SaveChangesAsync(ct);
                await _uow.CommitAsync(ct);
                return Result.Ok();
            }
            catch
            {
                await _uow.RollbackAsync(ct);
                throw;
            }
        }
    }
}
