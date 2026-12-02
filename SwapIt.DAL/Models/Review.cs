using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Rating and feedback left by a transaction party for another user after order completion (BR-11, BR-17).
    /// Contributes to the user's public trust rating.
    /// </summary>
    public class Review
    {
        public Guid Id { get; set; }
        /// <summary>Numeric rating from 1 to 5 stars.</summary>
        public byte Rating { get; set; }
        /// <summary>Optional text review commentary.</summary>
        public string? Comment { get; set; }
        /// <summary>UTC timestamp when the review was submitted.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Associated completed order; each party can review the other once per order.</summary>
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>User who authored the review.</summary>
        public Guid ReviewerId { get; set; }
        public ApplicationUser? Reviewer { get; set; }

        /// <summary>User receiving the review and rating score.</summary>
        public Guid ReviewedUserId { get; set; }
        public ApplicationUser? ReviewedUser { get; set; }
    }
}
