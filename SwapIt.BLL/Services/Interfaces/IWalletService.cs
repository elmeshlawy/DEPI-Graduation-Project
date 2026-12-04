using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Wallet;
using SwapIt.DAL.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IWalletService
    {
        Task<Result<WalletSummaryDto>> GetWalletSummaryAsync(Guid userId, CancellationToken ct = default);
        Task<Result<WalletOperationResultDto>> TopUpFromCardAsync(Guid userId, WalletCardOperationDto dto, CancellationToken ct = default);
        Task<Result<WalletOperationResultDto>> WithdrawToCardAsync(Guid userId, WalletCardOperationDto dto, CancellationToken ct = default);
        Task<Wallet> EnsureWalletAsync(Guid userId, CancellationToken ct = default);
    }
}
