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
    public class SwapOrderRepository : GenericRepository<Order>, ISwapOrderRepository
    {
        public SwapOrderRepository(AppDbContext context) : base(context) { }

        public async Task<Order?> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: Must be a party to this swap order
            return await _set.AsNoTracking()
                .Where(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == userId))
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories.OrderBy(h => h.ChangedAt))
                .Include(o => o.Reviews)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<Order?> GetSwapOrderForConfirmationAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default)
        {
            // IDOR Protection: Must be a party to this swap order
            var q = track ? _set : _set.AsNoTracking();

            return await q.Where(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == userId))
                          .Include(o => o.OrderParties)
                              .ThenInclude(p => p.User)
                          .Include(o => o.OrderItems)
                              .ThenInclude(i => i.Listing)
                                  .ThenInclude(l => l!.ListingImages)
                          .FirstOrDefaultAsync(ct);
        }

        public async Task<Order?> GetSwapOrderByProposalIdAsync(Guid proposalId, Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: Must be a party to this swap order
            return await _set.AsNoTracking()
                .Where(o => o.SwapProposalId == proposalId && o.OrderParties.Any(p => p.UserId == userId))
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IReadOnlyList<Order>> GetUserSwapOrdersAsync(Guid userId, OrderStatus? status = null, CancellationToken ct = default)
        {
            // IDOR Protection: User must be a party
            var q = _set.AsNoTracking()
                .Where(o => (o.Type == OrderType.Swap || o.Type == OrderType.Both) &&
                            o.OrderParties.Any(p => p.UserId == userId));

            if (status.HasValue)
            {
                q = q.Where(o => o.Status == status.Value);
            }

            return await q.OrderByDescending(o => o.CreatedAt)
                          .Include(o => o.OrderItems)
                              .ThenInclude(i => i.Listing)
                                  .ThenInclude(l => l!.ListingImages)
                          .Include(o => o.OrderParties)
                              .ThenInclude(p => p.User)
                          .ToListAsync(ct);
        }
    }
}
