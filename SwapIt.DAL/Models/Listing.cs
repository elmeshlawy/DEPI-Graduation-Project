using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SwapIt.DAL.Models
{
    public class Listing
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ItemCondition Condition { get; set; }
        public string Governorate { get; set; } = string.Empty;

        public ListingType ListingType { get; set; }

        [NotMapped]
        public ListingType Type
        {
            get => ListingType;
            set => ListingType = value;
        }

        public decimal? Price { get; set; }
        public bool AcceptAnyCategory { get; set; } = true;

        public string? WantedDescription { get; set; }
        public decimal CashTopUp { get; set; }
        public ListingStatus Status { get; set; } = ListingStatus.Active;
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigation Properties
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
