using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.Rules
{
    /// <summary>
    /// Resolves swap price difference direction and normalized non-negative amount,
    /// preserving the historical meaning of existing listings, proposals, and orders.
    /// </summary>
    public static class PriceDifferenceRules
    {
        public static (PriceDifferenceDirection Direction, decimal Amount) Resolve(
            PriceDifferenceDirection? storedDirection,
            decimal? storedAmount)
        {
            var rawAmount = storedAmount ?? 0m;
            if (rawAmount <= 0m)
            {
                return (PriceDifferenceDirection.None, 0m);
            }

            var rounded = Math.Round(rawAmount, 2, MidpointRounding.AwayFromZero);

            if (storedDirection.HasValue)
            {
                return storedDirection.Value == PriceDifferenceDirection.None
                    ? (PriceDifferenceDirection.None, 0m)
                    : (storedDirection.Value, rounded);
            }

            // Legacy rows/entities with positive CashTopUp and null direction mean owner wants to receive from proposer.
            return (PriceDifferenceDirection.OwnerReceives, rounded);
        }

        public static (PriceDifferenceDirection Direction, decimal Amount) Resolve(Listing listing)
            => listing == null
                ? (PriceDifferenceDirection.None, 0m)
                : Resolve(listing.PriceDifferenceDirection, listing.CashTopUp);

        public static (PriceDifferenceDirection Direction, decimal Amount) Resolve(SwapProposal proposal)
            => proposal == null
                ? (PriceDifferenceDirection.None, 0m)
                : Resolve(proposal.PriceDifferenceDirection, proposal.CashTopUpAtProposal);

        public static (PriceDifferenceDirection Direction, decimal Amount) Resolve(Order order)
            => order == null
                ? (PriceDifferenceDirection.None, 0m)
                : Resolve(order.PriceDifferenceDirection, order.CashTopUp);
    }
}
