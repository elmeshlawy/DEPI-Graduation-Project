using SwapIt.BLL.DTOs.Fee;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.BLL.Rules
{
    public interface IFeeCalculator
    {
        SaleFeeSnapshotDto CalculateSaleBuyer(decimal itemPrice, FeeSettings settings);
        SaleFeeDetailsDto CalculateSaleDetails(decimal itemPrice, FeeSettings settings);
        SwapFeeSnapshotDto CalculateSwap(decimal cashTopUp, FeeSettings settings);
        SwapFeeSnapshotDto CalculateSwap(decimal cashTopUp, PriceDifferenceDirection direction, FeeSettings settings);
    }

    public class FeeCalculator : IFeeCalculator
    {
        public SaleFeeSnapshotDto CalculateSaleBuyer(decimal itemPrice, FeeSettings settings)
        {
            var price = Math.Round(itemPrice, 2, MidpointRounding.AwayFromZero);
            var shipping = Math.Round(settings.ShippingFee, 2, MidpointRounding.AwayFromZero);
            var total = Math.Round(price + shipping, 2, MidpointRounding.AwayFromZero);

            return new SaleFeeSnapshotDto
            {
                ItemPrice = price,
                ShippingFee = shipping,
                TotalAmount = total
            };
        }

        public SaleFeeDetailsDto CalculateSaleDetails(decimal itemPrice, FeeSettings settings)
        {
            var price = Math.Round(itemPrice, 2, MidpointRounding.AwayFromZero);
            var commissionPercent = Math.Round(settings.SaleCommissionPercent, 2, MidpointRounding.AwayFromZero);
            var commissionAmount = Math.Round(price * (commissionPercent / 100m), 2, MidpointRounding.AwayFromZero);
            var shipping = Math.Round(settings.ShippingFee, 2, MidpointRounding.AwayFromZero);
            var total = Math.Round(price + shipping, 2, MidpointRounding.AwayFromZero);
            var sellerEarnings = Math.Round(price - commissionAmount, 2, MidpointRounding.AwayFromZero);

            return new SaleFeeDetailsDto
            {
                ItemPrice = price,
                CommissionPercent = commissionPercent,
                CommissionAmount = commissionAmount,
                ShippingFee = shipping,
                TotalAmount = total,
                SellerEarnings = sellerEarnings
            };
        }

        public SwapFeeSnapshotDto CalculateSwap(decimal cashTopUp, FeeSettings settings)
        {
            var direction = cashTopUp > 0m
                ? PriceDifferenceDirection.OwnerReceives
                : PriceDifferenceDirection.None;
            return CalculateSwap(cashTopUp, direction, settings);
        }

        public SwapFeeSnapshotDto CalculateSwap(decimal cashTopUp, PriceDifferenceDirection direction, FeeSettings settings)
        {
            if (cashTopUp < 0)
                throw new ArgumentException("Cash top-up cannot be negative. Swaps only support zero or positive cash top-ups.", nameof(cashTopUp));

            var swapFee = Math.Round(settings.SwapFeePerParty, 2, MidpointRounding.AwayFromZero);
            var (effectiveDirection, topUp) = PriceDifferenceRules.Resolve(direction, cashTopUp);

            var proposerTopUp = effectiveDirection == PriceDifferenceDirection.OwnerReceives ? topUp : 0m;
            var ownerTopUp = effectiveDirection == PriceDifferenceDirection.OwnerPays ? topUp : 0m;

            // Swap platform fee is a fixed amount per party and INCLUDES shipping.
            // Therefore, NO separate shipping fee is added for swaps (OrderParty.ShippingFee = 0).
            return new SwapFeeSnapshotDto
            {
                SwapFeePerParty = swapFee,
                ShippingFee = 0m,
                CashTopUp = topUp,
                Proposer = new SwapPartyFeeDto
                {
                    PlatformFee = swapFee,
                    ShippingFee = 0m,
                    AmountToPay = Math.Round(swapFee + proposerTopUp, 2, MidpointRounding.AwayFromZero),
                    AmountToReceive = ownerTopUp
                },
                Owner = new SwapPartyFeeDto
                {
                    PlatformFee = swapFee,
                    ShippingFee = 0m,
                    AmountToPay = Math.Round(swapFee + ownerTopUp, 2, MidpointRounding.AwayFromZero),
                    AmountToReceive = proposerTopUp
                }
            };
        }
    }
}
