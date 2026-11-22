using System;

namespace SwapIt.DAL.Models
{
    public class Review
    {
        public Guid Id { get; set; }
        public byte Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigations
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid ReviewerId { get; set; }
        public ApplicationUser? Reviewer { get; set; }

        public Guid ReviewedUserId { get; set; }
        public ApplicationUser? ReviewedUser { get; set; }
    }
}
