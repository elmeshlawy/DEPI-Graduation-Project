using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    public class WalletRepository : GenericRepository<Wallet>, IWalletRepository
    {
        public WalletRepository(AppDbContext context) : base(context) { }

        public async Task<Wallet?> GetByUserIdAsync(Guid userId, bool track = false, CancellationToken ct = default)
        {
            var q = track ? _set : _set.AsNoTracking();
            return await q.FirstOrDefaultAsync(w => w.UserId == userId, ct);
        }

        public async Task<WalletTransaction?> GetByIdempotencyKeyAsync(Guid walletId, string idempotencyKey, CancellationToken ct = default)
        {
            return await _context.WalletTransactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.WalletId == walletId && t.IdempotencyKey == idempotencyKey, ct);
        }

        public async Task<WalletTransaction?> GetSucceededOrderTransactionAsync(Guid walletId, Guid orderId, WalletTransactionType type, CancellationToken ct = default)
        {
            return await _context.WalletTransactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.WalletId == walletId && t.OrderId == orderId && t.Type == type && t.Status == WalletTransactionStatus.Succeeded, ct);
        }

        public async Task<IReadOnlyList<WalletTransaction>> GetTransactionsByWalletIdAsync(Guid walletId, int max = 100, CancellationToken ct = default)
        {
            return await _context.WalletTransactions
                .AsNoTracking()
                .Where(t => t.WalletId == walletId)
                .Include(t => t.Order)
                .OrderByDescending(t => t.CreatedAt)
                .Take(max)
                .ToListAsync(ct);
        }

        public async Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct = default)
        {
            await _context.WalletTransactions.AddAsync(transaction, ct);
        }

        public async Task<IReadOnlyList<WalletTransaction>> GetSucceededTransactionsByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
        {
            if (orderIds == null || orderIds.Count == 0)
            {
                return Array.Empty<WalletTransaction>();
            }

            return await _context.WalletTransactions
                .AsNoTracking()
                .Where(t => t.OrderId.HasValue &&
                            orderIds.Contains(t.OrderId.Value) &&
                            t.Status == WalletTransactionStatus.Succeeded)
                .ToListAsync(ct);
        }
    }
}
