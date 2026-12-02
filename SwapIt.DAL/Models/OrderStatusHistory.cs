using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Audit trail entry capturing every lifecycle transition of an order (BR-11, BR-12).
    /// Records the previous status, new status, timestamp, acting user, and optional note.
    /// </summary>
    public class OrderStatusHistory
    {
        public Guid Id { get; set; }
        /// <summary>Status prior to this transition, or null for initial order creation.</summary>
        public OrderStatus? FromStatus { get; set; }
        /// <summary>New status applied by this transition.</summary>
        public OrderStatus ToStatus { get; set; }
        /// <summary>Optional note, courier tracking reference, or cancellation reason (BR-12, BR-13).</summary>
        public string? Note { get; set; }
        /// <summary>UTC timestamp when the transition occurred.</summary>
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>User ID of the party or administrator who triggered the status update.</summary>
        public Guid? ChangedByUserId { get; set; }
        public ApplicationUser? ChangedByUser { get; set; }
    }
}
