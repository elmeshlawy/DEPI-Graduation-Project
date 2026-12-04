using SwapIt.BLL.DTOs.Order;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminOrderListItemDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderType Type { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PlatformFees { get; set; }
        public string PartiesSummary { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class AdminOrderFilterDto
    {
        public string? Search { get; set; }
        public OrderType? Type { get; set; }
        public OrderStatus? Status { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? SortBy { get; set; } = "newest";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class AdminOrderPartyDetailsDto
    {
        public Guid PartyId { get; set; }
        public PartyRole Role { get; set; }
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? AddressLabel { get; set; }
        public string? Street { get; set; }
        public string? City { get; set; }
        public string? Governorate { get; set; }
        public decimal PlatformFee { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal AmountToPay { get; set; }
        public decimal AmountToReceive { get; set; }
        public bool DetailsConfirmed { get; set; }
        public bool ReceiptConfirmed { get; set; }
    }

    public class AdminOrderItemDetailsDto
    {
        public Guid ItemId { get; set; }
        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public decimal? PriceSnapshot { get; set; }
        public string? ImagePath { get; set; }
        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public string FromUserName { get; set; } = string.Empty;
        public string ToUserName { get; set; } = string.Empty;
    }

    public class AdminOrderNoteDto
    {
        public Guid Id { get; set; }
        public Guid OrderId { get; set; }
        public Guid AdminId { get; set; }
        public string AdminName { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class AdminOrderDetailsDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderType Type { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public bool IsWalletManagedPayment { get; set; }
        public string PaymentLedgerSummary { get; set; } = string.Empty;
        public decimal? CommissionPercent { get; set; }
        public string? CancelReason { get; set; }
        public string? CancelledByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public List<AdminOrderPartyDetailsDto> Parties { get; set; } = new();
        public List<AdminOrderItemDetailsDto> Items { get; set; } = new();
        public List<OrderStatusHistoryDto> StatusHistories { get; set; } = new();
        public List<AdminOrderNoteDto> Notes { get; set; } = new();
        public List<OrderStatus> AvailableNextStatuses { get; set; } = new();

        public bool IsReadOnly => Status == OrderStatus.Completed || Status == OrderStatus.Cancelled;
        public bool CanCancel => !IsReadOnly;
        public bool RequiresCancelReason => Status == OrderStatus.Shipped || Status == OrderStatus.Delivered;

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public string? InternalNote { get; set; }
        public string? ProblemNote { get; set; }
    }

    public class ExportCsvResultDto
    {
        public string FileName { get; set; } = string.Empty;
        public byte[] FileBytes { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = "text/csv";
    }
}
