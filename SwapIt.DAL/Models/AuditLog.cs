using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Immutable record of privileged administrative actions (e.g. user blocks, order cancellations, fee changes).
    /// Used by administrators for compliance, dispute resolution, and security oversight (BR-12, BR-16).
    /// </summary>
    public class AuditLog
    {
        public Guid Id { get; set; }
        /// <summary>Type of action performed (e.g., "BlockUser", "UpdateFeeSettings", "CancelOrder").</summary>
        public string Action { get; set; } = string.Empty;
        /// <summary>Target entity type affected (e.g., "ApplicationUser", "Order", "FeeSettings").</summary>
        public string EntityType { get; set; } = string.Empty;
        /// <summary>Identifier of the targeted entity.</summary>
        public string EntityId { get; set; } = string.Empty;
        /// <summary>JSON snapshot of state before the administrative mutation.</summary>
        public string? OldValue { get; set; }
        /// <summary>JSON snapshot of state after the administrative mutation.</summary>
        public string? NewValue { get; set; }
        /// <summary>Mandatory justification provided by the admin performing the action (BR-13).</summary>
        public string? Reason { get; set; }
        /// <summary>UTC timestamp when the audit log record was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Guid? AdminUserId { get; set; }
        public ApplicationUser? AdminUser { get; set; }
    }
}
