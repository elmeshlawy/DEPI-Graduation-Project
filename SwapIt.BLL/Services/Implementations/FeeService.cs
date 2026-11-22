using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Fee;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Repositories.Interfaces;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class FeeService : IFeeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFeeCalculator _feeCalculator;

        public FeeService(IUnitOfWork unitOfWork, IFeeCalculator feeCalculator)
        {
            _unitOfWork = unitOfWork;
            _feeCalculator = feeCalculator;
        }

        public async Task<Result<FeeSettingsDto>> GetCurrentSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _unitOfWork.Settings.GetFeeSettingsAsync(ct);
            return Result<FeeSettingsDto>.Ok(new FeeSettingsDto
            {
                Id = settings.Id,
                SwapFeePerParty = settings.SwapFeePerParty,
                SaleCommissionPercent = settings.SaleCommissionPercent,
                ShippingFee = settings.ShippingFee,
                UpdatedAt = settings.UpdatedAt,
                UpdatedByUserId = settings.UpdatedByUserID
            });
        }

        public async Task<Result<SaleFeeSnapshotDto>> BuildSaleBuyerSnapshotAsync(decimal price, CancellationToken ct = default)
        {
            if (price <= 0)
                return Result<SaleFeeSnapshotDto>.Fail(ErrorCode.ValidationError, "Item price must be greater than zero.");

            var settings = await _unitOfWork.Settings.GetFeeSettingsAsync(ct);
            var snapshot = _feeCalculator.CalculateSaleBuyer(price, settings);
            return Result<SaleFeeSnapshotDto>.Ok(snapshot);
        }

        public async Task<Result<SaleFeeDetailsDto>> BuildSaleDetailsSnapshotAsync(decimal price, CancellationToken ct = default)
        {
            if (price <= 0)
                return Result<SaleFeeDetailsDto>.Fail(ErrorCode.ValidationError, "Item price must be greater than zero.");

            var settings = await _unitOfWork.Settings.GetFeeSettingsAsync(ct);
            var snapshot = _feeCalculator.CalculateSaleDetails(price, settings);
            return Result<SaleFeeDetailsDto>.Ok(snapshot);
        }

        public async Task<Result<SwapFeeSnapshotDto>> BuildSwapSnapshotAsync(decimal cashTopUp, CancellationToken ct = default)
        {
            if (cashTopUp < 0)
                return Result<SwapFeeSnapshotDto>.Fail(ErrorCode.ValidationError, "Cash top-up cannot be negative. Swaps only support zero or positive cash top-up.");

            var settings = await _unitOfWork.Settings.GetFeeSettingsAsync(ct);
            var snapshot = _feeCalculator.CalculateSwap(cashTopUp, settings);
            return Result<SwapFeeSnapshotDto>.Ok(snapshot);
        }
    }
}
