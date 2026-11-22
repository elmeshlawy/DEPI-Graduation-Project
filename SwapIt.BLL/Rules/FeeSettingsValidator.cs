using SwapIt.BLL.Common;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.Rules
{
    public static class FeeSettingsValidator
    {
        public const decimal MaxFee = 10000.0m;

        public static Result Validate(decimal swapFeePerParty, decimal saleCommissionPercent, decimal shippingFee)
        {
            var errors = new Dictionary<string, string[]>();

            if (swapFeePerParty < 0)
            {
                errors["SwapFeePerParty"] = new[] { "Swap platform fee cannot be negative." };
            }
            else if (swapFeePerParty > MaxFee)
            {
                errors["SwapFeePerParty"] = new[] { $"Swap platform fee cannot exceed {MaxFee:N0} EGP." };
            }
            else if (decimal.Round(swapFeePerParty, 2) != swapFeePerParty)
            {
                errors["SwapFeePerParty"] = new[] { "Swap platform fee cannot have more than 2 decimal places." };
            }

            if (saleCommissionPercent < 0 || saleCommissionPercent > 100)
            {
                errors["SaleCommissionPercent"] = new[] { "Sale commission percentage must be between 0% and 100%." };
            }
            else if (decimal.Round(saleCommissionPercent, 2) != saleCommissionPercent)
            {
                errors["SaleCommissionPercent"] = new[] { "Sale commission percentage cannot have more than 2 decimal places." };
            }

            if (shippingFee < 0)
            {
                errors["ShippingFee"] = new[] { "Shipping fee cannot be negative." };
            }
            else if (shippingFee > MaxFee)
            {
                errors["ShippingFee"] = new[] { $"Shipping fee cannot exceed {MaxFee:N0} EGP." };
            }
            else if (decimal.Round(shippingFee, 2) != shippingFee)
            {
                errors["ShippingFee"] = new[] { "Shipping fee cannot have more than 2 decimal places." };
            }

            if (errors.Count > 0)
            {
                return Result.Fail(ErrorCode.ValidationError, "Fee settings validation failed.", errors);
            }

            return Result.Ok();
        }
    }
}
