using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    public class Report
    {
        public Guid Id { get; set; }
        public ReportTargetType TargetType { get; set; }
        public Guid TargetId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ReportStatus Status { get; set; } = ReportStatus.Open;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Review & Moderation audit
        public Guid? ReviewedByUserId { get; set; }
        public ApplicationUser? ReviewedByUser { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? AdminNote { get; set; }

        // Navigations
        public Guid ReporterId { get; set; }
        public ApplicationUser? Reporter { get; set; }
    }
}
