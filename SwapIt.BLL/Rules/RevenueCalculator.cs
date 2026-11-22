using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    public static class RevenueCalculator
    {
        public static decimal CalculatePlatformRevenue(Order order)
        {
            if (order.Status != OrderStatus.Completed)
            {
                return 0m;
            }

            if (order.Type == OrderType.Sale)
            {
                return order.CommissionAmount ?? 0m;
            }

            if (order.Type == OrderType.Swap)
            {
                // Swap platform revenue is the sum of platform fees from both parties (cash top-up is NOT platform revenue)
                var partiesFeeSum = order.OrderParties?.Sum(p => p.PlatformFee) ?? 0m;
                if (partiesFeeSum > 0m)
                {
                    return partiesFeeSum;
                }

                // Fallback to Order.TotalAmount minus shipping if parties not loaded
                return (order.TotalAmount ?? 0m) - (order.CashTopUp ?? 0m);
            }

            return 0m;
        }

        public static decimal CalculateOrderTotal(Order order)
        {
            if (order.Type == OrderType.Sale)
            {
                return (order.ItemPrice ?? 0m) + (order.ShippingFee ?? 0m);
            }

            return order.TotalAmount ?? 0m;
        }
    }
}
