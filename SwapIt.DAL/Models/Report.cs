using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// User moderation report submitted against a suspected abusive listing, user, or order.
    /// Handled by administrators in the moderation dashboard to investigate policy violations (BR-16).
    /// </summary>
    public class Report
    {
        public Guid Id { get; set; }
        /// <summary>Target entity domain (Listing, User, Order).</summary>
        public ReportTargetType TargetType { get; set; }
        /// <summary>Identifier of the reported listing, user, or order.</summary>
        public Guid TargetId { get; set; }
        /// <summary>Short reason category selected by the reporter.</summary>
        public string Reason { get; set; } = string.Empty;
        /// <summary>Detailed description and evidence submitted by the reporter.</summary>
        public string? Description { get; set; }
        /// <summary>Current moderation resolution state (Open, Reviewed, Dismissed).</summary>
        public ReportStatus Status { get; set; } = ReportStatus.Open;
        /// <summary>UTC timestamp when the report was submitted.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Review & Moderation audit
        public Guid? ReviewedByUserId { get; set; }
        public ApplicationUser? ReviewedByUser { get; set; }
        /// <summary>UTC timestamp when the report was evaluated by an administrator.</summary>
        public DateTime? ReviewedAt { get; set; }
        /// <summary>Internal moderation notes written by the reviewing administrator.</summary>
        public string? AdminNote { get; set; }

        public Guid ReporterId { get; set; }
        public ApplicationUser? Reporter { get; set; }
    }
}
