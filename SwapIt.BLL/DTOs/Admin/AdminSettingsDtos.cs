using System;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminFeeSettingsDto
    {
        public int Id { get; set; }
        public decimal SwapFeePerParty { get; set; }
        public decimal SaleCommissionPercent { get; set; }
        public decimal ShippingFee { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? UpdatedByAdminName { get; set; }
    }

    public class UpdateFeeSettingsDto
    {
        public decimal SwapFeePerParty { get; set; }
        public decimal SaleCommissionPercent { get; set; }
        public decimal ShippingFee { get; set; }
    }
}
