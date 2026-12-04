using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IWalletRepository : IGenericRepository<Wallet>
    {
        Task<Wallet?> GetByUserIdAsync(Guid userId, bool track = false, CancellationToken ct = default);
        Task<WalletTransaction?> GetByIdempotencyKeyAsync(Guid walletId, string idempotencyKey, CancellationToken ct = default);
        Task<WalletTransaction?> GetSucceededOrderTransactionAsync(Guid walletId, Guid orderId, WalletTransactionType type, CancellationToken ct = default);
        Task<IReadOnlyList<WalletTransaction>> GetTransactionsByWalletIdAsync(Guid walletId, int max = 100, CancellationToken ct = default);
        Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct = default);
        Task<IReadOnlyList<WalletTransaction>> GetSucceededTransactionsByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<WalletTransaction>>(Array.Empty<WalletTransaction>());
    }
}
