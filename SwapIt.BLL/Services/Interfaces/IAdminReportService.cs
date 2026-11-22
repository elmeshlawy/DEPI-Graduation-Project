using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminReportService
    {
        Task<Result<PagedResult<AdminReportListItemDto>>> GetReportsAsync(Guid adminId, AdminReportFilterDto filter, CancellationToken ct = default);
        Task<Result> MarkReviewedAsync(Guid adminId, ResolveReportDto dto, CancellationToken ct = default);
        Task<Result> DismissReportAsync(Guid adminId, ResolveReportDto dto, CancellationToken ct = default);
    }
}
