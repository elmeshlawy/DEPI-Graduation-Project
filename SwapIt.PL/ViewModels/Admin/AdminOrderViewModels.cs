using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminOrderListItemViewModel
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

    public class AdminOrdersFilterViewModel
    {
        [Display(Name = "Search")]
        public string? Search { get; set; }

        [Display(Name = "Order Type")]
        public OrderType? Type { get; set; }

        [Display(Name = "Order Status")]
        public OrderStatus? Status { get; set; }

        [Display(Name = "Payment Status")]
        public PaymentStatus? PaymentStatus { get; set; }

        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public string? SortBy { get; set; } = "newest";
        public int Page { get; set; } = 1;
    }

    public class AdminOrdersIndexViewModel
    {
        public AdminOrdersFilterViewModel Filter { get; set; } = new AdminOrdersFilterViewModel();
        public IEnumerable<AdminOrderListItemViewModel> Orders { get; set; } = new List<AdminOrderListItemViewModel>();
        public int TotalOrders { get; set; }
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class AdminOrderPartyDetailsViewModel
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

    public class AdminOrderItemDetailsViewModel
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

    public class AdminOrderDetailsViewModel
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

        public List<AdminOrderPartyDetailsViewModel> Parties { get; set; } = new List<AdminOrderPartyDetailsViewModel>();
        public List<AdminOrderItemDetailsViewModel> Items { get; set; } = new List<AdminOrderItemDetailsViewModel>();
        public IEnumerable<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();
        public List<OrderStatus> AvailableNextStatuses { get; set; } = new List<OrderStatus>();

        public bool IsReadOnly => Status == OrderStatus.Completed || Status == OrderStatus.Cancelled;

        // Courier form fields
        [Display(Name = "Select courier")]
        [StringLength(100)]
        public string? CourierName { get; set; }

        [Display(Name = "Tracking Number")]
        [StringLength(100)]
        public string? TrackingNumber { get; set; }

        public bool IsHistoricalCustomCourier =>
            !string.IsNullOrWhiteSpace(CourierName) &&
            !SwapIt.BLL.Rules.CourierCatalog.IsValid(CourierName);

        // Status update
        public OrderStatus NewStatus { get; set; }
        public string? StatusNote { get; set; }

        // Payment status update
        public PaymentStatus NewPaymentStatus { get; set; }

        // Cancel order modal
        [Display(Name = "Cancellation Reason")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Cancellation reason must be at least 5 characters.")]
        public string? CancellationReason { get; set; }

        // Internal note
        [Display(Name = "Internal Note")]
        [StringLength(500)]
        public string? InternalNote { get; set; }

        public List<AdminOrderNoteViewModel> Notes { get; set; } = new List<AdminOrderNoteViewModel>();
    }

    public class AdminOrderNoteViewModel
    {
        public Guid Id { get; set; }
        public Guid OrderId { get; set; }
        public Guid AdminId { get; set; }
        public string AdminName { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
