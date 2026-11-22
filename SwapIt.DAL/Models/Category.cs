using System;
using System.Collections.Generic;

namespace SwapIt.DAL.Models
{
    public class Category
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public ICollection<ListingAcceptedCategory> ListingAcceptedCategories { get; set; } = new List<ListingAcceptedCategory>();
    }
}
