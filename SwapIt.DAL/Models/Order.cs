using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents an executed transaction in the marketplace (Sale or Swap) (BR-02, BR-04, BR-07).
    /// Stores immutable financial and address snapshots at order placement time (BR-08, BR-09, BR-10).
    /// Uses RowVersion for optimistic concurrency during order state machine transitions (BR-11).
    /// </summary>
    public class Order
    {
        public Guid Id { get; set; }
        /// <summary>Human-readable unique tracking identifier formatted as ORD-YYYYMMDD-XXXX (BR-08).</summary>
        public string OrderNumber { get; set; } = string.Empty;
        /// <summary>Current state within the OrderStateMachine (BR-11).</summary>
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        /// <summary>Transaction mode: Sale (direct purchase) or Swap (barter trade) (BR-01, BR-09, BR-10).</summary>
        public OrderType Type { get; set; } = OrderType.Sale;
        /// <summary>Payment settlement method (Wallet, CashOnDelivery, or OnlineSimulated).</summary>
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Wallet;
        /// <summary>Settlement status (Unpaid, Paid, Refunded).</summary>
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

        // Sale / Order financial snapshot fields (BR-08: captured at order time; immutable against future fee changes)
        /// <summary>Snapshot of listing item price at time of purchase (BR-08, BR-09).</summary>
        public decimal? ItemPrice { get; set; }
        /// <summary>Snapshot of commission percentage applied to seller (BR-08, BR-09).</summary>
        public decimal? CommissionPercent { get; set; }
        /// <summary>Snapshot of monetary commission retained by platform from seller (BR-08, BR-09).</summary>
        public decimal? CommissionAmount { get; set; }
        /// <summary>Snapshot of flat shipping fee charged to buyer in a sale (BR-08, BR-09).</summary>
        public decimal? ShippingFee { get; set; }
        /// <summary>Snapshot of total monetary amount paid by buyer = ItemPrice + ShippingFee (BR-09).</summary>
        public decimal? TotalAmount { get; set; }
        /// <summary>Snapshot of agreed price difference magnitude in a swap order (BR-01, BR-10).</summary>
        public decimal? CashTopUp { get; set; }
        /// <summary>
        /// Direction of the swap price difference relative to the target listing owner.
        /// Null on legacy orders preserves historical meaning (CashTopUp &gt; 0 means OwnerReceives).
        /// </summary>
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }

        // Delivery Address Snapshot (direct order level) - captures address at purchase time (BR-17)
        /// <summary>Snapshot of recipient address label (e.g., "Home").</summary>
        public string? DeliveryAddressLabel { get; set; }
        /// <summary>Snapshot of recipient delivery street address.</summary>
        public string? DeliveryStreet { get; set; }
        /// <summary>Snapshot of recipient city.</summary>
        public string? DeliveryCity { get; set; }
        /// <summary>Snapshot of recipient governorate.</summary>
        public string? DeliveryGovernorate { get; set; }
        /// <summary>Snapshot of recipient phone number for courier contact.</summary>
        public string? DeliveryPhoneNumber { get; set; }

        // Logistics & Fulfillment
        /// <summary>Shipping courier or carrier service handling package delivery.</summary>
        public string? CourierName { get; set; }
        /// <summary>Waybill or courier package tracking code.</summary>
        public string? TrackingNumber { get; set; }
        /// <summary>UTC timestamp when package was marked Shipped.</summary>
        public DateTime? ShippedAt { get; set; }
        /// <summary>UTC timestamp when package was marked Delivered.</summary>
        public DateTime? DeliveredAt { get; set; }

        // Cancellation & Notes (BR-13)
        /// <summary>Mandatory explanation recorded when an order is cancelled (BR-13).</summary>
        public string? CancelReason { get; set; }
        /// <summary>User ID of party or admin who initiated order cancellation (BR-12, BR-13).</summary>
        public Guid? CancelledByUserId { get; set; }
        public ApplicationUser? CancelledByUser { get; set; }
        /// <summary>Escalation problem note recorded by buyer or seller reporting shipment issues.</summary>
        public string? ProblemNote { get; set; }
        /// <summary>Administrative internal notes for customer support investigation.</summary>
        public string? InternalNote { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        /// <summary>UTC timestamp when order entered terminal Completed state (BR-11).</summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>
        /// Concurrency token updated by SQL Server on each change to prevent race conditions during transitions (BR-04, BR-11).
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        /// <summary>Originating swap proposal if this order was spawned from an accepted trade offer (BR-07).</summary>
        public Guid? SwapProposalId { get; set; }
        public SwapProposal? SwapProposal { get; set; }

        public ICollection<OrderStatusHistory> OrderStatusHistories { get; set; } = new List<OrderStatusHistory>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<OrderParty> OrderParties { get; set; } = new List<OrderParty>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<OrderNote> OrderNotes { get; set; } = new List<OrderNote>();
    }
}
