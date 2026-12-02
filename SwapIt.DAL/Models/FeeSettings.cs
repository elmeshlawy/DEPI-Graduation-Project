using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Singleton database record storing the active system fee structure (BR-08).
    /// Used by FeeCalculator during checkout to compute commissions and shipping.
    /// Orders capture their own snapshot so future fee changes never alter past orders.
    /// </summary>
    public class FeeSettings
    {
        /// <summary>Fixed singleton primary key (always 1).</summary>
        public int Id { get; set; } = 1;
        /// <summary>Flat platform fee charged to each party in a swap transaction (BR-10).</summary>
        public decimal SwapFeePerParty { get; set; }
        /// <summary>Commission percentage deducted from seller revenue in a sale order (e.g. 5.0 for 5%) (BR-09).</summary>
        public decimal SaleCommissionPercent { get; set; }
        /// <summary>Flat shipping cost charged to the buyer in a sale order (BR-09).</summary>
        public decimal ShippingFee { get; set; }
        /// <summary>UTC timestamp when the settings were last modified by an administrator.</summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Guid? UpdatedByUserID { get; set; }
        public ApplicationUser? UpdatedByUser { get; set; }
    }
}
