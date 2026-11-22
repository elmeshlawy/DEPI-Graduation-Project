using System;

namespace SwapIt.DAL.Models
{
    public class FeeSettings
    {
        public int Id { get; set; } = 1;
        public decimal SwapFeePerParty { get; set; }
        public decimal SaleCommissionPercent { get; set; }
        public decimal ShippingFee { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigations
        public Guid? UpdatedByUserID { get; set; }
        public ApplicationUser? UpdatedByUser { get; set; }
    }
}
