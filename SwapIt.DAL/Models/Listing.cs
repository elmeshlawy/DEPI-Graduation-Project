using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents an item offered on the marketplace for sale, swap, or both (BR-01, BR-02).
    /// Enforces optimistic concurrency via RowVersion (BR-04) and soft-deletion (BR-14).
    /// </summary>
    public class Listing
    {
        public Guid Id { get; set; }
        /// <summary>Headline title of the listed item.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>Detailed description of item specifications and history.</summary>
        public string Description { get; set; } = string.Empty;
        /// <summary>Item condition grade (New, LikeNew, Good, Fair, Poor).</summary>
        public ItemCondition Condition { get; set; }
        /// <summary>Egyptian governorate where the item is physically located (BR-17).</summary>
        public string Governorate { get; set; } = string.Empty;

        /// <summary>Transaction mode: Sale, Swap, or Both (BR-01).</summary>
        public ListingType ListingType { get; set; }

        [NotMapped]
        public ListingType Type
        {
            get => ListingType;
            set => ListingType = value;
        }

        /// <summary>Required selling price for Sale/Both listings; null or unused for Swap-only (BR-01).</summary>
        public decimal? Price { get; set; }
        /// <summary>If true, accepts swap offers from any category; if false, restricted by AcceptedCategories.</summary>
        public bool AcceptAnyCategory { get; set; } = true;

        /// <summary>Text description of desired trade items when listing supports swaps.</summary>
        public string? WantedDescription { get; set; }
        /// <summary>Optional cash top-up amount (always non-negative magnitude) for a swap trade (BR-01, BR-10).</summary>
        public decimal CashTopUp { get; set; }
        /// <summary>
        /// Direction of the swap price difference relative to the listing owner.
        /// Null on legacy rows preserves historical meaning (CashTopUp &gt; 0 means OwnerReceives).
        /// </summary>
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }
        /// <summary>Current state: Active, Reserved, Sold, Swapped, Inactive (BR-03, BR-04).</summary>
        public ListingStatus Status { get; set; } = ListingStatus.Active;
        /// <summary>Soft-delete flag; soft-deleted listings are filtered out from public queries (BR-14).</summary>
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Concurrency token updated by SQL Server on every row modification (BR-04).
        /// Prevents race conditions when two users simultaneously place orders or accept swaps.
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigation Properties
        /// <summary>Identifier of the user who owns the listing; cannot trade with self (BR-05).</summary>
        public Guid OwnerId { get; set; }
        public ApplicationUser? Owner { get; set; }

        public Guid CategoryId { get; set; }
        public Category? Category { get; set; }

        public ICollection<ListingImage> ListingImages { get; set; } = new List<ListingImage>();
        public ICollection<SwapProposal> SwapProposals { get; set; } = new List<SwapProposal>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<ListingAcceptedCategory> ListingAcceptedCategories { get; set; } = new List<ListingAcceptedCategory>();

        [NotMapped]
        public ICollection<ListingAcceptedCategory> AcceptedCategories => ListingAcceptedCategories;
    }
}
