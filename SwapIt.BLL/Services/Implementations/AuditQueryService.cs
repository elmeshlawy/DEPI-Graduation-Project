using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AuditQueryService : IAuditQueryService
    {
        private readonly IUnitOfWork _uow;
        private readonly IIdentityBridge _identityBridge;

        public AuditQueryService(IUnitOfWork uow, IIdentityBridge identityBridge)
        {
            _uow = uow;
            _identityBridge = identityBridge;
        }

        public async Task<Result<AdminAuditLogsResultDto>> GetAuditLogsAsync(
            Guid adminId,
            AdminAuditLogFilterDto filter,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminAuditLogsResultDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var page = Math.Max(1, filter.Page);
            var pageSize = filter.PageSize <= 0 ? 20 : filter.PageSize;

            var (logs, totalCount) = await _uow.AuditLogs.GetAuditLogsPagedAsync(
                filter.Search,
                filter.EntityType,
                filter.Action,
                filter.FromDate,
                filter.ToDate,
                page,
                pageSize,
                ct);

            var entityTypes = await _uow.AuditLogs.GetDistinctEntityTypesAsync(ct);
            var actions = await _uow.AuditLogs.GetDistinctActionsAsync(ct);

            var dtos = logs.Select(l => new AuditLogItemDto
            {
                Id = l.Id,
                Action = l.Action,
                EntityType = l.EntityType,
                EntityId = l.EntityId,
                OldValue = l.OldValue,
                NewValue = l.NewValue,
                Reason = l.Reason,
                AdminUserId = l.AdminUserId,
                AdminUserName = l.AdminUser?.FullName ?? "System",
                AdminEmail = l.AdminUser?.Email ?? string.Empty,
                CreatedAt = l.CreatedAt
            }).ToList();

            var result = new AdminAuditLogsResultDto
            {
                PagedLogs = new PagedResult<AuditLogItemDto>(dtos, totalCount, page, pageSize),
                EntityTypes = entityTypes,
                Actions = actions
            };

            return Result<AdminAuditLogsResultDto>.Ok(result);
        }
    }
}
