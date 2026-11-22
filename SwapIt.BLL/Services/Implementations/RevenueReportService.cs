using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class RevenueReportService : IRevenueReportService
    {
        private readonly IUnitOfWork _uow;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public RevenueReportService(
            IUnitOfWork uow,
            IIdentityBridge identityBridge,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _identityBridge = identityBridge;
            _timeProvider = timeProvider;
        }

        public async Task<Result<AdminRevenueReportDto>> GetRevenueReportAsync(
            Guid adminId,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminRevenueReportDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var from = fromDate ?? now.AddDays(-30);
            var to = toDate ?? now;

            if (from > to)
            {
                return Result<AdminRevenueReportDto>.Fail(
                    ErrorCode.ValidationError, "From date cannot be after To date.");
            }

            if ((to - from).TotalDays > 730)
            {
                return Result<AdminRevenueReportDto>.Fail(
                    ErrorCode.ValidationError, "Date range cannot exceed 2 years.");
            }

            var orders = await _uow.Orders.GetCompletedOrdersForRevenueReportAsync(from, to, ct);

            var orderDtos = new List<AdminRevenueOrderItemDto>(orders.Count);
            decimal totalGmv = 0m;
            decimal totalCommission = 0m;
            decimal totalSwapFees = 0m;

            foreach (var o in orders)
            {
                var platformFee = RevenueCalculator.CalculatePlatformRevenue(o);
                var shippingFee = o.Type == OrderType.Sale ? (o.ShippingFee ?? 0m) : 0m;
                var totalAmount = o.TotalAmount ?? 0m;
                var commission = o.CommissionAmount ?? 0m;

                totalGmv += totalAmount;
                if (o.Type == OrderType.Sale)
                {
                    totalCommission += commission;
                }
                else
                {
                    totalSwapFees += o.OrderParties.Sum(p => p.PlatformFee);
                }

                string partiesSummary;
                if (o.Type == OrderType.Sale)
                {
                    var buyer = o.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
                    var seller = o.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Seller);
                    var buyerName = buyer?.User?.FullName ?? "Buyer";
                    var sellerName = seller?.User?.FullName ?? "Seller";
                    partiesSummary = $"{buyerName} (Buyer) → {sellerName} (Seller)";
                }
                else
                {
                    var proposer = o.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Proposer);
                    var owner = o.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Owner);
                    var proposerName = proposer?.User?.FullName ?? "Proposer";
                    var ownerName = owner?.User?.FullName ?? "Owner";
                    partiesSummary = $"{proposerName} ⇄ {ownerName}";
                }

                orderDtos.Add(new AdminRevenueOrderItemDto
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    Type = o.Type,
                    OrderTotal = totalAmount,
                    PlatformFeeEarned = platformFee,
                    ShippingFee = shippingFee,
                    CompletedAt = o.CompletedAt ?? o.CreatedAt,
                    PartiesSummary = partiesSummary
                });
            }

            var totalNetRevenue = totalCommission + totalSwapFees;

            // Generate Chart.js continuous trend datasets
            var chartLabels = new List<string>();
            var chartRevenue = new List<decimal>();
            var chartOrderCounts = new List<int>();

            var totalDays = (to.Date - from.Date).TotalDays;

            if (totalDays <= 60)
            {
                // Group daily
                for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
                {
                    var nextDay = d.AddDays(1);
                    var dayOrders = orders.Where(o =>
                    {
                        var completed = o.CompletedAt ?? o.CreatedAt;
                        return completed >= d && completed < nextDay;
                    }).ToList();

                    chartLabels.Add(d.ToString("MMM dd"));
                    chartRevenue.Add(dayOrders.Sum(o => RevenueCalculator.CalculatePlatformRevenue(o)));
                    chartOrderCounts.Add(dayOrders.Count);
                }
            }
            else
            {
                // Group monthly
                var currentMonth = new DateTime(from.Year, from.Month, 1);
                var endMonth = new DateTime(to.Year, to.Month, 1);

                while (currentMonth <= endMonth)
                {
                    var nextMonth = currentMonth.AddMonths(1);
                    var monthOrders = orders.Where(o =>
                    {
                        var completed = o.CompletedAt ?? o.CreatedAt;
                        return completed >= currentMonth && completed < nextMonth;
                    }).ToList();

                    chartLabels.Add(currentMonth.ToString("MMM yyyy"));
                    chartRevenue.Add(monthOrders.Sum(o => RevenueCalculator.CalculatePlatformRevenue(o)));
                    chartOrderCounts.Add(monthOrders.Count);

                    currentMonth = nextMonth;
                }
            }

            var reportDto = new AdminRevenueReportDto
            {
                FromDate = from,
                ToDate = to,
                TotalOrdersCompleted = orders.Count,
                TotalGMV = totalGmv,
                TotalCommissionEarned = totalCommission,
                TotalSwapFeesEarned = totalSwapFees,
                TotalNetRevenue = totalNetRevenue,
                Orders = orderDtos,
                ChartLabels = chartLabels,
                ChartRevenue = chartRevenue,
                ChartOrderCounts = chartOrderCounts
            };

            return Result<AdminRevenueReportDto>.Ok(reportDto);
        }
    }
}
