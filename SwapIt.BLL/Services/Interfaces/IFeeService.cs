using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Fee;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IFeeService
    {
        Task<Result<FeeSettingsDto>> GetCurrentSettingsAsync(CancellationToken ct = default);
        Task<Result<SaleFeeSnapshotDto>> BuildSaleBuyerSnapshotAsync(decimal price, CancellationToken ct = default);
        Task<Result<SaleFeeDetailsDto>> BuildSaleDetailsSnapshotAsync(decimal price, CancellationToken ct = default);
        Task<Result<SwapFeeSnapshotDto>> BuildSwapSnapshotAsync(decimal cashTopUp, CancellationToken ct = default);
    }
}
