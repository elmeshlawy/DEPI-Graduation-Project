using System;

namespace SwapIt.DAL.Models
{
    public class ListingAcceptedCategory
    {
        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }

        public Guid CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
