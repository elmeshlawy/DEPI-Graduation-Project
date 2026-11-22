using System;

namespace SwapIt.DAL.Models
{
    public class OrderNote
    {
        public Guid Id { get; set; }
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }
        public Guid AdminId { get; set; }
        public ApplicationUser? Admin { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
