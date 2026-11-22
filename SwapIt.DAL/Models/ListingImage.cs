using System;

namespace SwapIt.DAL.Models
{
    public class ListingImage
    {
        public Guid Id { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public bool IsCover { get; set; } = false;
        public int SortOrder { get; set; }

        // Navigation Properties
        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
