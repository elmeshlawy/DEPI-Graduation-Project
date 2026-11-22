using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.DTOs.Trust
{
    public class ReviewContextDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string ItemTitle { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public Guid ReviewedUserId { get; set; }
        public string ReviewedUserName { get; set; } = string.Empty;
    }

    public class CreateReviewDto
    {
        public Guid OrderId { get; set; }
        public byte Rating { get; set; }
        public string? Comment { get; set; }
    }

    public class CreateReportDto
    {
        public ReportTargetType TargetType { get; set; }
        public Guid TargetId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
