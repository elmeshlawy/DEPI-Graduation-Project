using System;
using System.Collections.Generic;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveListings { get; set; }
        public int OrdersWaitingAction { get; set; }
        public decimal TotalFeesEarned { get; set; }

        public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = new Dictionary<OrderStatus, int>();

        public IEnumerable<AdminOrderListItemViewModel> RecentOrders { get; set; } = new List<AdminOrderListItemViewModel>();

        // Chart.js Data
        public List<string> ChartLabels { get; set; } = new List<string>();
        public List<int> MonthlyOrderCounts { get; set; } = new List<int>();
        public List<decimal> MonthlyRevenue { get; set; } = new List<decimal>();
    }
}
