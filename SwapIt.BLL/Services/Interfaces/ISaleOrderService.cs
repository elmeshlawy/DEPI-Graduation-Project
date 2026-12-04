using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Order;
using SwapIt.DAL.Models.Enums;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface ISaleOrderService
    {
        Task<Result<CheckoutSummaryDto>> GetCheckoutSummaryAsync(Guid listingId, Guid buyerId, CancellationToken ct = default);
        Task<Result<OrderConfirmationDto>> PlaceOrderAsync(PlaceSaleOrderDto dto, Guid buyerId, CancellationToken ct = default);
        Task<Result<BuyerOrderDetailsDto>> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default);
        Task<Result<SellerOrderDetailsDto>> GetSellerOrderDetailsAsync(Guid orderId, Guid sellerId, CancellationToken ct = default);
        Task<Result<PagedResult<BuyerOrderSummaryDto>>> GetMyPurchasesPagedAsync(Guid buyerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);
        Task<Result<(PagedResult<SellerOrderSummaryDto> PagedOrders, decimal TotalNetEarnings)>> GetMySalesPagedAsync(Guid sellerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default);
        Task<Result> SellerConfirmOrderAsync(Guid orderId, Guid sellerId, CancellationToken ct = default);
        Task<Result> SellerRejectOrderAsync(Guid orderId, Guid sellerId, string? reason, CancellationToken ct = default);
        Task<Result> BuyerCancelOrderAsync(Guid orderId, Guid buyerId, string? reason, CancellationToken ct = default);
        Task<Result> BuyerConfirmReceiptAsync(Guid orderId, Guid buyerId, CancellationToken ct = default);
        Task<Result> RecordLateSaleReceiptAsync(Guid orderId, Guid buyerId, CancellationToken ct = default);
        Task<Result> BuyerReportProblemAsync(Guid orderId, Guid buyerId, string note, CancellationToken ct = default);
    }
}
