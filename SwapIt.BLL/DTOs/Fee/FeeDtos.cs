using System;

namespace SwapIt.BLL.DTOs.Fee
{
    public class FeeSettingsDto
    {
        public int Id { get; set; } = 1;
        public decimal SwapFeePerParty { get; set; }
        public decimal SaleCommissionPercent { get; set; }
        public decimal ShippingFee { get; set; }
        public DateTime UpdatedAt { get; set; }
        public Guid? UpdatedByUserId { get; set; }
    }

    /// <summary>
    /// Buyer-facing sale fee snapshot. MUST NOT contain platform commission.
    /// </summary>
    public class SaleFeeSnapshotDto
    {
        public decimal ItemPrice { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalAmount { get; set; }
    }

    /// <summary>
    /// Seller/Admin-facing sale fee snapshot. Contains full commission and net payout breakdown.
    /// </summary>
    public class SaleFeeDetailsDto
    {
        public decimal ItemPrice { get; set; }
        public decimal CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal SellerEarnings { get; set; }
    }

    public class SwapPartyFeeDto
    {
        public decimal PlatformFee { get; set; }

        /// <summary>
        /// Shipping fee is 0 for swaps because the fixed swap platform fee includes shipping.
        /// </summary>
        public decimal ShippingFee { get; set; } = 0m;

        public decimal AmountToPay { get; set; }
        public decimal AmountToReceive { get; set; }
    }

    /// <summary>
    /// Swap fee snapshot containing financial breakdown for both Proposer and Owner/Target parties.
    /// The swap fee is a fixed amount per party and INCLUDES shipping (OrderParty.ShippingFee = 0).
    /// Cash top-up is zero or positive only (proposer AmountToPay = swapFee + topUp; owner AmountToPay = swapFee, owner AmountToReceive = topUp).
    /// </summary>
    public class SwapFeeSnapshotDto
    {
        public decimal SwapFeePerParty { get; set; }

        /// <summary>
        /// Always 0 for swaps because shipping is included in the fixed SwapFeePerParty.
        /// </summary>
        public decimal ShippingFee { get; set; } = 0m;

        public decimal CashTopUp { get; set; }
        public SwapPartyFeeDto Proposer { get; set; } = new();
        public SwapPartyFeeDto Owner { get; set; } = new();
    }
}
