using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Join entity defining the categories acceptable for swap trade proposals against a listing (BR-01, BR-06).
    /// Composite key is (ListingId, CategoryId). Used when AcceptAnyCategory is false.
    /// </summary>
    public class ListingAcceptedCategory
    {
        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }

        public Guid CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
