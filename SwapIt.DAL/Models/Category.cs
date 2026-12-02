using System;
using System.Collections.Generic;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents an item classification used for organizing listings and matching swap preferences (BR-01, BR-06).
    /// Controlled by administrators; inactive categories cannot receive new listings.
    /// </summary>
    public class Category
    {
        public Guid Id { get; set; }
        /// <summary>Unique display name of the category (e.g., "Electronics", "Books").</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Soft toggle controlling whether users can select this category for new listings.</summary>
        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public ICollection<ListingAcceptedCategory> ListingAcceptedCategories { get; set; } = new List<ListingAcceptedCategory>();
    }
}
