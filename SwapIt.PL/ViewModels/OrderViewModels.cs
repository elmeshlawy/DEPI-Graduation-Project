using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels
{
    public class CheckoutViewModel
    {
        public Guid ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string? ListingImagePath { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal ShippingFee { get; set; } = 50.0m;
        public decimal TotalAmount => ItemPrice + ShippingFee;
        public string SellerName { get; set; } = string.Empty;
        public string SellerGovernorate { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a delivery address.")]
        [Display(Name = "Delivery Address")]
        public Guid SelectedAddressId { get; set; }

        public IEnumerable<Address> SavedAddresses { get; set; } = new List<Address>();

        [Required(ErrorMessage = "Please select a payment method.")]
        [Display(Name = "Payment Method")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

        // Simulated card fields
        [Display(Name = "Simulated Card Number")]
        public string? CardNumber { get; set; }

        [Display(Name = "Expiry Date (MM/YY)")]
        public string? CardExpiry { get; set; }

        [Display(Name = "CVV")]
        public string? CardCvv { get; set; }

        [StringLength(300, ErrorMessage = "Notes cannot exceed 300 characters.")]
        [Display(Name = "Delivery Instructions / Notes (Optional)")]
        public string? Notes { get; set; }
    }

    public class OrderConfirmationViewModel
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

    public class BuyerOrderSummaryViewModel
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

    public class MyPurchasesViewModel
    {
        public IEnumerable<BuyerOrderSummaryViewModel> Orders { get; set; } = new List<BuyerOrderSummaryViewModel>();
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class BuyerOrderDetailsViewModel
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? CancelReason { get; set; }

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

        public string SellerName { get; set; } = string.Empty;
        public string SellerGovernorate { get; set; } = string.Empty;
        public decimal SellerRating { get; set; } = 5.0m;

        public string DeliveryAddress { get; set; } = string.Empty;
        public string DeliveryGovernorate { get; set; } = string.Empty;

        public IEnumerable<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();

        public bool CanCancel => Status == OrderStatus.Pending || Status == OrderStatus.AwaitingConfirmation || Status == OrderStatus.Confirmed;
        public bool CanConfirmReceipt => Status == OrderStatus.Delivered;
        public bool CanReview => Status == OrderStatus.Completed;
        public bool HasReviewed { get; set; }
        public bool CanReport => Status != OrderStatus.Cancelled;
    }

    public class SellerOrderSummaryViewModel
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
        public string BuyerName { get; set; } = string.Empty; // Privacy: Buyer Name only!
        public DateTime CreatedAt { get; set; }
    }

    public class MySalesViewModel
    {
        public IEnumerable<SellerOrderSummaryViewModel> Orders { get; set; } = new List<SellerOrderSummaryViewModel>();
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
        public string ActiveTab { get; set; } = "all";
        public decimal TotalNetEarnings { get; set; }
    }

    public class SellerOrderDetailsViewModel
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

        public string BuyerName { get; set; } = string.Empty; // Privacy: Name only!
        public string BuyerGovernorate { get; set; } = string.Empty; // Governorate only

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public IEnumerable<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();

        public bool CanConfirm => Status == OrderStatus.Pending;
        public bool CanReject => Status == OrderStatus.Pending;
        public bool CanCancel => Status == OrderStatus.Confirmed;
    }
}
