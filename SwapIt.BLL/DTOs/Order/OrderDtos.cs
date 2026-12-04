using SwapIt.BLL.DTOs.Address;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Order
{
    public class CheckoutSummaryDto
    {
        public Guid ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string? ListingImagePath { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalAmount => ItemPrice + ShippingFee;
        public decimal WalletBalance { get; set; }
        public decimal Shortfall => Math.Max(0m, TotalAmount - WalletBalance);
        public bool HasSufficientFunds => WalletBalance >= TotalAmount;
        public string SellerName { get; set; } = string.Empty;
        public string SellerGovernorate { get; set; } = string.Empty;
        public IReadOnlyList<AddressDto> SavedAddresses { get; set; } = new List<AddressDto>();
    }

    public class PlaceSaleOrderDto
    {
        public Guid ListingId { get; set; }
        public Guid DeliveryAddressId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }

        public string? Notes { get; set; }
    }

    public class OrderConfirmationDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public Guid ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string? ListingImagePath { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string DeliveryAddressSummary { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class BuyerOrderSummaryDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public decimal? PriceSnapshot { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalPaid { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BuyerOrderDetailsDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? CancelReason { get; set; }
        public string? ProblemNote { get; set; }

        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public decimal? PriceSnapshot { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalPaid { get; set; }

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        // Privacy (BR-17): Name, governorate, rating only. No phone or street.
        public string SellerName { get; set; } = string.Empty;
        public string SellerGovernorate { get; set; } = string.Empty;
        public decimal SellerRating { get; set; } = 5.0m;

        public string DeliveryAddress { get; set; } = string.Empty;
        public string DeliveryGovernorate { get; set; } = string.Empty;

        public IReadOnlyList<OrderStatusHistoryDto> StatusHistories { get; set; } = new List<OrderStatusHistoryDto>();

        public bool ReceiptConfirmed { get; set; }
        public decimal WalletPaidAmount { get; set; }
        public decimal WalletRefundedAmount { get; set; }
        public bool HasReviewed { get; set; }
    }

    public class SellerOrderSummaryDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal NetEarnings { get; set; }
        public OrderStatus Status { get; set; }
        public string BuyerName { get; set; } = string.Empty; // Privacy: Name only
        public DateTime CreatedAt { get; set; }
    }

    public class SellerOrderDetailsDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public DateTime CreatedAt { get; set; }

        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal NetEarnings { get; set; }

        // Privacy (BR-17): Buyer Name and Governorate only
        public string BuyerName { get; set; } = string.Empty;
        public string BuyerGovernorate { get; set; } = string.Empty;

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public string? ProblemNote { get; set; }
        public string? CancelReason { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool BuyerReceiptConfirmed { get; set; }
        public decimal WalletCreditedAmount { get; set; }

        public IReadOnlyList<OrderStatusHistoryDto> StatusHistories { get; set; } = new List<OrderStatusHistoryDto>();
    }

    public class OrderStatusHistoryDto
    {
        public Guid Id { get; set; }
        public OrderStatus? FromStatus { get; set; }
        public OrderStatus ToStatus { get; set; }
        public string? Note { get; set; }
        public DateTime ChangedAt { get; set; }
        public string ChangedByName { get; set; } = string.Empty;
    }

    public class CancelOrderDto
    {
        public Guid OrderId { get; set; }
        public string? Reason { get; set; }
    }
}
