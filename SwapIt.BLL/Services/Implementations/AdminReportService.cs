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
    public class AdminReportService : IAdminReportService
    {
        private readonly IUnitOfWork _uow;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public AdminReportService(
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

        public async Task<Result<PagedResult<AdminReportListItemDto>>> GetReportsAsync(
            Guid adminId,
            AdminReportFilterDto filter,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<PagedResult<AdminReportListItemDto>>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var q = _uow.Reports.Query(track: false);

            if (filter.TargetType.HasValue)
            {
                q = q.Where(r => r.TargetType == filter.TargetType.Value);
            }

            if (filter.Status.HasValue)
            {
                q = q.Where(r => r.Status == filter.Status.Value);
            }

            var totalCount = await q.CountAsync(ct);

            var page = Math.Max(1, filter.Page);
            var pageSize = filter.PageSize <= 0 ? 15 : filter.PageSize;

            var reports = await q.OrderByDescending(r => r.CreatedAt)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Include(r => r.Reporter)
                                 .Include(r => r.ReviewedByUser)
                                 .ToListAsync(ct);

            if (reports.Count == 0)
            {
                return Result<PagedResult<AdminReportListItemDto>>.Ok(
                    new PagedResult<AdminReportListItemDto>(new List<AdminReportListItemDto>(), totalCount, page, pageSize));
            }

            // Batch resolve target names for the current page
            var listingIds = reports.Where(r => r.TargetType == ReportTargetType.Listing)
                                    .Select(r => r.TargetId)
                                    .Distinct()
                                    .ToList();

            var userIds = reports.Where(r => r.TargetType == ReportTargetType.User)
                                 .Select(r => r.TargetId)
                                 .Distinct()
                                 .ToList();

            var orderIds = reports.Where(r => r.TargetType == ReportTargetType.Order)
                                  .Select(r => r.TargetId)
                                  .Distinct()
                                  .ToList();

            var listingsDict = listingIds.Count > 0
                ? await _uow.Listings.Query(track: false)
                            .IgnoreQueryFilters()
                            .Where(l => listingIds.Contains(l.Id))
                            .ToDictionaryAsync(l => l.Id, l => l.Title, ct)
                : new Dictionary<Guid, string>();

            var usersDict = userIds.Count > 0
                ? await _uow.Repository<ApplicationUser>().Query(track: false)
                            .Where(u => userIds.Contains(u.Id))
                            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct)
                : new Dictionary<Guid, string>();

            var ordersDict = orderIds.Count > 0
                ? await _uow.Orders.Query(track: false)
                            .Where(o => orderIds.Contains(o.Id))
                            .ToDictionaryAsync(o => o.Id, o => o.OrderNumber, ct)
                : new Dictionary<Guid, string>();

            var items = reports.Select(r =>
            {
                string targetTitleOrName;
                string targetLink;

                switch (r.TargetType)
                {
                    case ReportTargetType.Listing:
                        targetTitleOrName = listingsDict.TryGetValue(r.TargetId, out var title)
                            ? title
                            : $"Listing #{r.TargetId.ToString().Substring(0, 8)}";
                        targetLink = $"/Listings/Details/{r.TargetId}";
                        break;

                    case ReportTargetType.User:
                        targetTitleOrName = usersDict.TryGetValue(r.TargetId, out var name)
                            ? name
                            : $"User #{r.TargetId.ToString().Substring(0, 8)}";
                        targetLink = $"/Users/Profile/{r.TargetId}";
                        break;

                    case ReportTargetType.Order:
                        targetTitleOrName = ordersDict.TryGetValue(r.TargetId, out var orderNum)
                            ? $"Order #{orderNum}"
                            : $"Order #{r.TargetId.ToString().Substring(0, 8)}";
                        targetLink = $"/Admin/Orders/Details/{r.TargetId}";
                        break;

                    default:
                        targetTitleOrName = $"Target #{r.TargetId.ToString().Substring(0, 8)}";
                        targetLink = "#";
                        break;
                }

                return new AdminReportListItemDto
                {
                    Id = r.Id,
                    TargetType = r.TargetType,
                    TargetId = r.TargetId,
                    TargetTitleOrName = targetTitleOrName,
                    TargetLink = targetLink,
                    ReporterId = r.ReporterId,
                    ReporterName = r.Reporter?.FullName ?? string.Empty,
                    ReporterEmail = r.Reporter?.Email ?? string.Empty,
                    Reason = r.Reason,
                    Description = r.Description ?? string.Empty,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    ReviewedByAdminName = r.ReviewedByUser?.FullName,
                    ReviewedAt = r.ReviewedAt,
                    AdminNote = r.AdminNote
                };
            }).ToList();

            return Result<PagedResult<AdminReportListItemDto>>.Ok(
                new PagedResult<AdminReportListItemDto>(items, totalCount, page, pageSize));
        }

        public async Task<Result> MarkReviewedAsync(Guid adminId, ResolveReportDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var report = await _uow.Reports.GetByIdAsync(dto.ReportId, ct);
            if (report == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Report not found.");
            }

            var oldStatus = report.Status.ToString();
            report.Status = ReportStatus.Reviewed;
            report.ReviewedByUserId = adminId;
            report.ReviewedAt = _timeProvider.GetUtcNow().UtcDateTime;
            report.AdminNote = dto.AdminNote?.Trim();

            // Audit record
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "ReviewReport",
                EntityType = "Report",
                EntityId = report.Id.ToString(),
                OldValue = $"Status: {oldStatus}",
                NewValue = "Status: Reviewed",
                Reason = string.IsNullOrWhiteSpace(dto.AdminNote) ? "Report marked as reviewed" : dto.AdminNote.Trim(),
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> DismissReportAsync(Guid adminId, ResolveReportDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var report = await _uow.Reports.GetByIdAsync(dto.ReportId, ct);
            if (report == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Report not found.");
            }

            var oldStatus = report.Status.ToString();
            report.Status = ReportStatus.Dismissed;
            report.ReviewedByUserId = adminId;
            report.ReviewedAt = _timeProvider.GetUtcNow().UtcDateTime;
            report.AdminNote = dto.AdminNote?.Trim();

            // Audit record
            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "DismissReport",
                EntityType = "Report",
                EntityId = report.Id.ToString(),
                OldValue = $"Status: {oldStatus}",
                NewValue = "Status: Dismissed",
                Reason = string.IsNullOrWhiteSpace(dto.AdminNote) ? "Report dismissed" : dto.AdminNote.Trim(),
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }
    }
}
