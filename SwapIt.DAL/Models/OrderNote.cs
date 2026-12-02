using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Administrative or support note appended to an order for customer service tracking.
    /// Used by administrators in the Admin order details view for escalation notes.
    /// </summary>
    public class OrderNote
    {
        public Guid Id { get; set; }
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }
        /// <summary>Identifier of the administrator who authored the note.</summary>
        public Guid AdminId { get; set; }
        public ApplicationUser? Admin { get; set; }
        /// <summary>Content text of the internal note.</summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>UTC timestamp when the note was recorded.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
