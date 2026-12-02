using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents a many-to-many relationship tracking a user's bookmarked or favorited listings.
    /// Composite primary key is formed by (UserId, ListingId).
    /// </summary>
    public class Favorite
    {
        /// <summary>Foreign key for the bookmarking user.</summary>
        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }

        /// <summary>Foreign key for the favorited item listing.</summary>
        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }

        /// <summary>UTC timestamp when the favorite was added.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
