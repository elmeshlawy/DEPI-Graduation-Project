using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Audit log repository providing paginated filtering over administrative actions (BR-12, BR-16).
    /// Supports keyword search across actions, entities, justifications, and administrator names.
    /// </summary>
    public class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
    {
        public AuditLogRepository(AppDbContext context) : base(context) { }

        public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetAuditLogsPagedAsync(
            string? search,
            string? entityType,
            string? action,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            var q = _set.AsNoTracking();

            // Broad search matching against action name, entity type, target ID, reason, or admin full name
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(l => EF.Functions.Like(l.Action, $"%{term}%") ||
                                 EF.Functions.Like(l.EntityType, $"%{term}%") ||
                                 EF.Functions.Like(l.EntityId, $"%{term}%") ||
                                 (l.Reason != null && EF.Functions.Like(l.Reason, $"%{term}%")) ||
                                 (l.AdminUser != null && EF.Functions.Like(l.AdminUser.FullName, $"%{term}%")));
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                q = q.Where(l => l.EntityType == entityType);
            }

            if (!string.IsNullOrWhiteSpace(action))
            {
                q = q.Where(l => l.Action == action);
            }

            if (fromDate.HasValue)
            {
                q = q.Where(l => l.CreatedAt >= fromDate.Value);
            }

            // Inclusive date range: advance to next midnight to include all records on toDate
            if (toDate.HasValue)
            {
                var nextDay = toDate.Value.Date.AddDays(1);
                q = q.Where(l => l.CreatedAt < nextDay);
            }

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(l => l.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(l => l.AdminUser)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<IReadOnlyList<string>> GetDistinctEntityTypesAsync(CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Select(l => l.EntityType)
                             .Distinct()
                             .OrderBy(x => x)
                             .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<string>> GetDistinctActionsAsync(CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Select(l => l.Action)
                             .Distinct()
                             .OrderBy(x => x)
                             .ToListAsync(ct);
        }
    }
}
