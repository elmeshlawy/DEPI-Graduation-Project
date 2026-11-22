using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.DAL.Models
{
    public class Order
    {
        public Guid Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public OrderType Type { get; set; } = OrderType.Sale;
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

        // Sale / Order financial snapshot fields
        public decimal? ItemPrice { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal? CommissionAmount { get; set; }
        public decimal? ShippingFee { get; set; }
        public decimal? TotalAmount { get; set; }
        public decimal? CashTopUp { get; set; }

        // Delivery Address Snapshot (direct order level)
        public string? DeliveryAddressLabel { get; set; }
        public string? DeliveryStreet { get; set; }
        public string? DeliveryCity { get; set; }
        public string? DeliveryGovernorate { get; set; }
        public string? DeliveryPhoneNumber { get; set; }

        // Logistics & Fulfillment
        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        // Cancellation & Notes
        public string? CancelReason { get; set; }
        public Guid? CancelledByUserId { get; set; }
        public ApplicationUser? CancelledByUser { get; set; }
        public string? ProblemNote { get; set; }
        public string? InternalNote { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigations
        public Guid? SwapProposalId { get; set; }
        public SwapProposal? SwapProposal { get; set; }

        public ICollection<OrderStatusHistory> OrderStatusHistories { get; set; } = new List<OrderStatusHistory>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<OrderParty> OrderParties { get; set; } = new List<OrderParty>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<OrderNote> OrderNotes { get; set; } = new List<OrderNote>();
    }
}
