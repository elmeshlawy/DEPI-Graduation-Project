using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for querying immutable administrative audit log entries (BR-12, BR-16).
    /// Used exclusively by administrators to audit system configuration and moderation events.
    /// </summary>
    public interface IAuditLogRepository : IGenericRepository<AuditLog>
    {
        /// <summary>Retrieves paginated audit log entries matching search, entity type, action, and date range filters.</summary>
        Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetAuditLogsPagedAsync(
            string? search,
            string? entityType,
            string? action,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize,
            CancellationToken ct = default);

        /// <summary>Retrieves distinct entity types present in the audit log for populating admin filter dropdowns.</summary>
        Task<IReadOnlyList<string>> GetDistinctEntityTypesAsync(CancellationToken ct = default);
        /// <summary>Retrieves distinct action names recorded in the audit log for admin filter dropdowns.</summary>
        Task<IReadOnlyList<string>> GetDistinctActionsAsync(CancellationToken ct = default);
    }
}
