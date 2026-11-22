using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Trust;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IReportService
    {
        Task<Result> CreateReportAsync(CreateReportDto dto, Guid reporterId, CancellationToken ct = default);
    }
}
