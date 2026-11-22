using System;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels
{
    public class ReviewFormViewModel
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string ItemTitle { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public Guid ReviewedUserId { get; set; }
        public string ReviewedUserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a star rating.")]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Your Rating")]
        public byte Rating { get; set; } = 5;

        [StringLength(1000, ErrorMessage = "Comment cannot exceed 1000 characters.")]
        [Display(Name = "Your Review & Feedback")]
        public string? Comment { get; set; }
    }

    public class ReportFormViewModel
    {
        [Required]
        public ReportTargetType TargetType { get; set; } = ReportTargetType.Listing;

        [Required]
        public Guid TargetId { get; set; }

        public string TargetTitleOrName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a reason for reporting.")]
        [StringLength(100, ErrorMessage = "Reason cannot exceed 100 characters.")]
        [Display(Name = "Reason for Report")]
        public string Reason { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please provide detailed context about the issue.")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Please write at least 10 characters.")]
        [Display(Name = "Detailed Explanation")]
        public string Description { get; set; } = string.Empty;
    }
}
