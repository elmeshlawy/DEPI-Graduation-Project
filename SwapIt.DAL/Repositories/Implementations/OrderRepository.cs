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
    /// <summary>
    /// Order repository implementation managing order queries, IDOR protections, and fulfillment tracking (BR-02, BR-04, BR-08, BR-09, BR-11).
    /// Segregates buyer and seller order projections to enforce privacy and confidentiality (e.g. commission hiding, BR-09).
    /// </summary>
    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(AppDbContext context) : base(context) { }

        public async Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories.OrderByDescending(h => h.ChangedAt))
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, ct);
        }

        public async Task<Order?> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default)
        {
            // IDOR Protection: Query restricted to orders where requesting user is the Buyer (or swap participant)
            return await _set.AsNoTracking()
                .Where(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == buyerId && (p.Role == PartyRole.Buyer || p.Role == PartyRole.Owner || p.Role == PartyRole.Proposer)))
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories.OrderBy(h => h.ChangedAt))
                .Include(o => o.Reviews)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<Order?> GetSellerOrderDetailsAsync(Guid orderId, Guid sellerId, CancellationToken ct = default)
        {
            // IDOR Protection: Query restricted to orders where requesting user is the Seller
            return await _set.AsNoTracking()
                .Where(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == sellerId && p.Role == PartyRole.Seller))
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories.OrderBy(h => h.ChangedAt))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<Order?> GetUserOrderForActionAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default)
        {
            // IDOR Protection: Mutation allowed only if user is an involved party on the order
            var q = track ? _set : _set.AsNoTracking();

            return await q.Include(o => o.OrderParties)
                          .Include(o => o.OrderItems)
                          .Include(o => o.OrderStatusHistories)
                          .FirstOrDefaultAsync(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == userId), ct);
        }

        public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMyPurchasesPagedAsync(Guid buyerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            // IDOR Protection: User must be Buyer on Sale orders (or buyer party)
            var q = _set.AsNoTracking()
                .Where(o => o.OrderParties.Any(p => p.UserId == buyerId && (p.Role == PartyRole.Buyer || (o.Type == OrderType.Sale && p.Role != PartyRole.Seller))));

            if (status.HasValue)
            {
                q = q.Where(o => o.Status == status.Value);
            }

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(o => o.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(o => o.OrderItems)
                                   .ThenInclude(i => i.Listing)
                                       .ThenInclude(l => l!.ListingImages)
                               .Include(o => o.OrderParties)
                                   .ThenInclude(p => p.User)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMySalesPagedAsync(Guid sellerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            // IDOR Protection: User must be Seller
            var q = _set.AsNoTracking()
                .Where(o => o.OrderParties.Any(p => p.UserId == sellerId && p.Role == PartyRole.Seller));

            if (status.HasValue)
            {
                q = q.Where(o => o.Status == status.Value);
            }

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(o => o.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(o => o.OrderItems)
                                   .ThenInclude(i => i.Listing)
                                       .ThenInclude(l => l!.ListingImages)
                               .Include(o => o.OrderParties)
                                   .ThenInclude(p => p.User)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<bool> HasActiveOrderForListingAsync(Guid listingId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .AnyAsync(o => o.OrderItems.Any(i => i.ListingId == listingId && i.IsActive) &&
                               o.Status != OrderStatus.Cancelled &&
                               o.Status != OrderStatus.Completed, ct);
        }

        public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetOrdersAdminPagedAsync(
            string? search,
            OrderType? type,
            OrderStatus? status,
            PaymentStatus? paymentStatus,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            var q = _set.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(o => EF.Functions.Like(o.OrderNumber, $"%{term}%") ||
                                 o.OrderItems.Any(i => EF.Functions.Like(i.TitleSnapshot, $"%{term}%")) ||
                                 o.OrderParties.Any(p => p.User != null && EF.Functions.Like(p.User.FullName, $"%{term}%")));
            }

            if (type.HasValue)
            {
                q = q.Where(o => o.Type == type.Value);
            }

            if (status.HasValue)
            {
                q = q.Where(o => o.Status == status.Value);
            }

            if (paymentStatus.HasValue)
            {
                q = q.Where(o => o.PaymentStatus == paymentStatus.Value);
            }

            if (fromDate.HasValue)
            {
                q = q.Where(o => o.CreatedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var nextDay = toDate.Value.Date.AddDays(1);
                q = q.Where(o => o.CreatedAt < nextDay);
            }

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(o => o.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(o => o.OrderItems)
                                   .ThenInclude(i => i.Listing)
                                       .ThenInclude(l => l!.ListingImages)
                               .Include(o => o.OrderParties)
                                   .ThenInclude(p => p.User)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<Order?> GetOrderDetailsAdminAsync(Guid orderId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories.OrderBy(h => h.ChangedAt))
                    .ThenInclude(h => h.ChangedByUser)
                .Include(o => o.CancelledByUser)
                .Include(o => o.Reviews)
                .Include(o => o.OrderNotes.OrderByDescending(n => n.CreatedAt))
                    .ThenInclude(n => n.Admin)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);
        }

        public async Task<IReadOnlyList<Order>> GetCompletedOrdersForRevenueReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            var q = _set.AsNoTracking().Where(o => o.Status == OrderStatus.Completed);

            if (fromDate.HasValue)
            {
                q = q.Where(o => (o.CompletedAt ?? o.CreatedAt) >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var nextDay = toDate.Value.Date.AddDays(1);
                q = q.Where(o => (o.CompletedAt ?? o.CreatedAt) < nextDay);
            }

            return await q.OrderByDescending(o => o.CompletedAt ?? o.CreatedAt)
                          .Include(o => o.OrderParties)
                              .ThenInclude(p => p.User)
                          .Include(o => o.OrderItems)
                          .ToListAsync(ct);
        }
    }
}
