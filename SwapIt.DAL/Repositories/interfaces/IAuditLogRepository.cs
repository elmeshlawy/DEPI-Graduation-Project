using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IAuditLogRepository : IGenericRepository<AuditLog>
    {
        Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetAuditLogsPagedAsync(
            string? search,
            string? entityType,
            string? action,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize,
            CancellationToken ct = default);

        Task<IReadOnlyList<string>> GetDistinctEntityTypesAsync(CancellationToken ct = default);
        Task<IReadOnlyList<string>> GetDistinctActionsAsync(CancellationToken ct = default);
    }
}
