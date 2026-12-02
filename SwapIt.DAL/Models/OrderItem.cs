using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Line item associated with an order, representing an item transferred between parties.
    /// In Sale orders, contains 1 item (Seller to Buyer) (BR-02).
    /// In Swap orders, contains 2 items (Owner to Proposer, and Proposer to Owner) (BR-07).
    /// </summary>
    public class OrderItem
    {
        public Guid Id { get; set; }
        /// <summary>Snapshot of listing title at order creation time (BR-08).</summary>
        public string TitleSnapshot { get; set; } = string.Empty;
        /// <summary>Snapshot of listing price at purchase time (null for swap items) (BR-08).</summary>
        public decimal? PriceSnapshot { get; set; }
        /// <summary>Active status flag for the order line item.</summary>
        public bool IsActive { get; set; } = true;

        // Logistics tracking per item (especially for Swaps where each party ships independently)
        /// <summary>Courier service handling this specific package shipment.</summary>
        public string? CourierName { get; set; }
        /// <summary>Courier tracking waybill number for this item.</summary>
        public string? TrackingNumber { get; set; }
        /// <summary>UTC timestamp when this item was dispatched.</summary>
        public DateTime? ShippedAt { get; set; }
        /// <summary>UTC timestamp when this item reached the destination user.</summary>
        public DateTime? DeliveredAt { get; set; }

        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }

        /// <summary>Sender party providing the item.</summary>
        public Guid FromUserId { get; set; }
        public ApplicationUser? FromUser { get; set; }

        /// <summary>Recipient party receiving the item.</summary>
        public Guid ToUserId { get; set; }
        public ApplicationUser? ToUser { get; set; }
    }
}
