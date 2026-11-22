using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public class AdminAuditLogFilterDto
    {
        public string? Search { get; set; }
        public string? EntityType { get; set; }
        public string? Action { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class AdminAuditLogsResultDto
    {
        public PagedResult<AuditLogItemDto> PagedLogs { get; set; } = new(new List<AuditLogItemDto>(), 0, 1, 20);
        public IReadOnlyList<string> EntityTypes { get; set; } = new List<string>();
        public IReadOnlyList<string> Actions { get; set; } = new List<string>();
    }

    public interface IAuditQueryService
    {
        Task<Result<AdminAuditLogsResultDto>> GetAuditLogsAsync(Guid adminId, AdminAuditLogFilterDto filter, CancellationToken ct = default);
    }
}
