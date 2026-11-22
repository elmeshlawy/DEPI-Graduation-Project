using SwapIt.DAL.Models.Enums;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminDashboardDto
    {
        public int TotalUsers { get; set; }
        public int ActiveListings { get; set; }
        public int OrdersWaitingAction { get; set; }
        public decimal TotalFeesEarned { get; set; }

        public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = new();

        public IReadOnlyList<AdminOrderListItemDto> RecentOrders { get; set; } = new List<AdminOrderListItemDto>();

        // Chart.js Datasets (30-day timeline)
        public List<string> ChartLabels { get; set; } = new();
        public List<int> MonthlyOrderCounts { get; set; } = new();
        public List<decimal> MonthlyRevenue { get; set; } = new();
    }
}
