using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IUnitOfWork _uow;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public AdminDashboardService(
            IUnitOfWork uow,
            IIdentityBridge identityBridge,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _identityBridge = identityBridge;
            _timeProvider = timeProvider;
        }

        public async Task<Result<AdminDashboardDto>> GetDashboardAsync(Guid adminId, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminDashboardDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var totalUsers = await _uow.Repository<ApplicationUser>().Query().CountAsync(ct);

            var activeListings = await _uow.Listings.Query()
                .CountAsync(l => l.Status == ListingStatus.Active && !l.IsDeleted, ct);

            // Orders waiting action: Confirmed (waiting shipment) + Shipped (waiting delivery confirmation)
            var ordersWaitingAction = await _uow.Orders.Query()
                .CountAsync(o => o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Shipped, ct);

            // Group orders by status
            var statusCounts = await _uow.Orders.Query()
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            var ordersByStatus = new Dictionary<OrderStatus, int>();
            foreach (OrderStatus status in Enum.GetValues(typeof(OrderStatus)))
            {
                ordersByStatus[status] = statusCounts.FirstOrDefault(sc => sc.Status == status)?.Count ?? 0;
            }

            // Total fees earned: Completed orders only (sale commissions + swap platform fees)
            var completedOrders = await _uow.Orders.Query()
                .Where(o => o.Status == OrderStatus.Completed)
                .Include(o => o.OrderParties)
                .ToListAsync(ct);

            var totalFeesEarned = completedOrders.Sum(o => RevenueCalculator.CalculatePlatformRevenue(o));

            // 10 most recent orders
            var (recentOrderEntities, _) = await _uow.Orders.GetOrdersAdminPagedAsync(
                search: null,
                type: null,
                status: null,
                paymentStatus: null,
                fromDate: null,
                toDate: null,
                page: 1,
                pageSize: 10,
                ct: ct);

            var recentOrders = recentOrderEntities.Select(o =>
            {
                var parties = o.OrderParties.Select(p => p.User?.FullName ?? p.Role.ToString()).ToList();
                var summary = string.Join(" & ", parties);

                return new AdminOrderListItemDto
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    Type = o.Type,
                    Status = o.Status,
                    PaymentMethod = o.PaymentMethod,
                    PaymentStatus = o.PaymentStatus,
                    TotalAmount = RevenueCalculator.CalculateOrderTotal(o),
                    PlatformFees = RevenueCalculator.CalculatePlatformRevenue(o),
                    PartiesSummary = summary,
                    CreatedAt = o.CreatedAt,
                    CompletedAt = o.CompletedAt
                };
            }).ToList();

            // 30-day timeline chart data
            var today = _timeProvider.GetUtcNow().UtcDateTime.Date;
            var startDate = today.AddDays(-29);

            var ordersInWindow = await _uow.Orders.Query()
                .Where(o => o.CreatedAt >= startDate)
                .Include(o => o.OrderParties)
                .ToListAsync(ct);

            var chartLabels = new List<string>();
            var monthlyOrderCounts = new List<int>();
            var monthlyRevenue = new List<decimal>();

            for (var day = startDate; day <= today; day = day.AddDays(1))
            {
                chartLabels.Add(day.ToString("MM/dd"));
                var dayOrders = ordersInWindow.Where(o => o.CreatedAt.Date == day).ToList();
                monthlyOrderCounts.Add(dayOrders.Count);

                var dayRevenue = dayOrders
                    .Where(o => o.Status == OrderStatus.Completed)
                    .Sum(o => RevenueCalculator.CalculatePlatformRevenue(o));

                monthlyRevenue.Add(dayRevenue);
            }

            var dto = new AdminDashboardDto
            {
                TotalUsers = totalUsers,
                ActiveListings = activeListings,
                OrdersWaitingAction = ordersWaitingAction,
                TotalFeesEarned = totalFeesEarned,
                OrdersByStatus = ordersByStatus,
                RecentOrders = recentOrders,
                ChartLabels = chartLabels,
                MonthlyOrderCounts = monthlyOrderCounts,
                MonthlyRevenue = monthlyRevenue
            };

            return Result.Ok(dto);
        }
    }
}
