using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for Sale orders and overall order queries (BR-02, BR-04, BR-08, BR-09, BR-11, BR-13).
    /// Provides role-based and IDOR-protected views (e.g., buyer view hides seller commission, BR-09).
    /// </summary>
    public interface IOrderRepository : IGenericRepository<Order>
    {
        /// <summary>Finds an order by its unique public tracking number (e.g. ORD-20261124-ABCD).</summary>
        Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);

        /// <summary>Retrieves order details for buyer view; strictly hides seller platform commission (IDOR protected, BR-09).</summary>
        Task<Order?> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default);
        /// <summary>Retrieves order details for seller view, including commission breakdown and net payout (IDOR protected, BR-09).</summary>
        Task<Order?> GetSellerOrderDetailsAsync(Guid orderId, Guid sellerId, CancellationToken ct = default);
        /// <summary>Retrieves order for mutation only if user is an involved party; verifies authorization (IDOR protected, BR-11).</summary>
        Task<Order?> GetUserOrderForActionAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default);
        /// <summary>Retrieves paginated purchase orders placed by the user (IDOR protected).</summary>
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMyPurchasesPagedAsync(Guid buyerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);
        /// <summary>Retrieves paginated sales received by the user (IDOR protected).</summary>
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetMySalesPagedAsync(Guid sellerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);

        /// <summary>Checks whether a listing is currently locked under any active/non-terminal order (BR-02, BR-04).</summary>
        Task<bool> HasActiveOrderForListingAsync(Guid listingId, CancellationToken ct = default);

        /// <summary>Administrative paginated search over all orders with multi-parameter filtering (BR-16).</summary>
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

        /// <summary>Retrieves comprehensive order details for administrative inspection and moderation.</summary>
        Task<Order?> GetOrderDetailsAdminAsync(Guid orderId, CancellationToken ct = default);
        /// <summary>Retrieves completed orders within date range for revenue and financial reporting (BR-08).</summary>
        Task<IReadOnlyList<Order>> GetCompletedOrdersForRevenueReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    }
}
