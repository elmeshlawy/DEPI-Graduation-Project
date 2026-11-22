using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminRevenueOrderItemViewModel
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderType Type { get; set; }
        public decimal OrderTotal { get; set; }
        public decimal PlatformFeeEarned { get; set; }
        public decimal ShippingFee { get; set; }
        public DateTime CompletedAt { get; set; }
        public string PartiesSummary { get; set; } = string.Empty;
    }

    public class AdminRevenueReportViewModel
    {
        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public int TotalOrdersCompleted { get; set; }
        public decimal TotalGMV { get; set; }
        public decimal TotalCommissionEarned { get; set; }
        public decimal TotalSwapFeesEarned { get; set; }
        public decimal TotalNetRevenue { get; set; }

        public IEnumerable<AdminRevenueOrderItemViewModel> Orders { get; set; } = new List<AdminRevenueOrderItemViewModel>();

        // Chart.js Datasets
        public List<string> ChartLabels { get; set; } = new List<string>();
        public List<decimal> ChartRevenue { get; set; } = new List<decimal>();
        public List<int> ChartOrderCounts { get; set; } = new List<int>();

        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class AdminReportListItemViewModel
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

    public class AdminModerationReportsIndexViewModel
    {
        public IEnumerable<AdminReportListItemViewModel> Reports { get; set; } = new List<AdminReportListItemViewModel>();
        public ReportStatus? Status { get; set; }
        public ReportTargetType? TargetType { get; set; }
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class ResolveReportViewModel
    {
        [Required]
        public Guid ReportId { get; set; }

        [StringLength(1000)]
        public string? AdminNote { get; set; }
    }
}
