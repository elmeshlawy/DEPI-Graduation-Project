using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminReportListItemDto
    {
        public Guid Id { get; set; }
        public ReportTargetType TargetType { get; set; }
        public Guid TargetId { get; set; }
        public string TargetTitleOrName { get; set; } = string.Empty;
        public string TargetLink { get; set; } = string.Empty;

        public Guid ReporterId { get; set; }
        public string ReporterName { get; set; } = string.Empty;
        public string ReporterEmail { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ReportStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        public string? ReviewedByAdminName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? AdminNote { get; set; }
    }

    public class AdminReportFilterDto
    {
        public ReportTargetType? TargetType { get; set; }
        public ReportStatus? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class ResolveReportDto
    {
        public Guid ReportId { get; set; }
        public string? AdminNote { get; set; }
    }
}
