using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminRevenueOrderItemDto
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

    public class AdminRevenueReportDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public int TotalOrdersCompleted { get; set; }
        public decimal TotalGMV { get; set; }
        public decimal TotalCommissionEarned { get; set; }
        public decimal TotalSwapFeesEarned { get; set; }
        public decimal TotalNetRevenue { get; set; }

        public IReadOnlyList<AdminRevenueOrderItemDto> Orders { get; set; } = new List<AdminRevenueOrderItemDto>();

        // Chart.js Datasets
        public List<string> ChartLabels { get; set; } = new();
        public List<decimal> ChartRevenue { get; set; } = new();
        public List<int> ChartOrderCounts { get; set; } = new();
    }
}
