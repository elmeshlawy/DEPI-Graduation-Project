using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IRevenueReportService
    {
        Task<Result<AdminRevenueReportDto>> GetRevenueReportAsync(Guid adminId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    }
}
