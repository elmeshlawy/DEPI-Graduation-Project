using System;

namespace SwapIt.DAL.Models
{
    public class OrderItem
    {
        public Guid Id { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public decimal? PriceSnapshot { get; set; }
        public bool IsActive { get; set; } = true;

        // Logistics tracking per item (especially for Swaps)
        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        // Navigations
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }

        public Guid FromUserId { get; set; }
        public ApplicationUser? FromUser { get; set; }

        public Guid ToUserId { get; set; }
        public ApplicationUser? ToUser { get; set; }
    }
}
