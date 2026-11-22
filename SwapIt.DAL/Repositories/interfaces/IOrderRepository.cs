using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);

        // IDOR protected
        Task<Order?> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default);
        Task<Order?> GetSellerOrderDetailsAsync(Guid orderId, Guid sellerId, CancellationToken ct = default);
        Task<Order?> GetUserOrderForActionAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default);
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMyPurchasesPagedAsync(Guid buyerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMySalesPagedAsync(Guid sellerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);

        Task<bool> HasActiveOrderForListingAsync(Guid listingId, CancellationToken ct = default);

        // Admin queries
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetOrdersAdminPagedAsync(
            string? search,
            OrderType? type,
            OrderStatus? status,
            PaymentStatus? paymentStatus,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize,
            CancellationToken ct = default);

        Task<Order?> GetOrderDetailsAdminAsync(Guid orderId, CancellationToken ct = default);
        Task<IReadOnlyList<Order>> GetCompletedOrdersForRevenueReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    }
}
