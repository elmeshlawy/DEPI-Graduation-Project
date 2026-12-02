using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// User alert record for order events, swap offers, ratings, and status transitions (BR-06, BR-07, BR-11).
    /// Used by notification hubs and user notification inboxes.
    /// </summary>
    public class Notification
    {
        public Guid Id { get; set; }
        /// <summary>Classification of notification event for UI icon and deep-link generation.</summary>
        public NotificationType Type { get; set; }
        /// <summary>Short alert summary headline.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>Detailed descriptive notification message.</summary>
        public string Message { get; set; } = string.Empty;
        /// <summary>Flag indicating whether the recipient has viewed the notification.</summary>
        public bool IsRead { get; set; } = false;
        /// <summary>Name of related domain entity (e.g., "Order", "SwapProposal", "Listing").</summary>
        public string? RelatedEntityType { get; set; }
        /// <summary>Primary key of the related entity to construct target links.</summary>
        public Guid? RelatedEntityId { get; set; }
        /// <summary>UTC timestamp when the notification was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
