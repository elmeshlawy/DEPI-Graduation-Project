using System;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminFeeSettingsViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Swap fee per party is required.")]
        [Range(0, 10000, ErrorMessage = "Swap fee must be 0 or greater.")]
        [Display(Name = "Swap Platform Fee Per Party (EGP)")]
        public decimal SwapFeePerParty { get; set; } = 30.0m;

        [Required(ErrorMessage = "Sale commission percentage is required.")]
        [Range(0, 100, ErrorMessage = "Sale commission must be between 0% and 100%.")]
        [Display(Name = "Sale Commission Percentage (%)")]
        public decimal SaleCommissionPercent { get; set; } = 5.0m;

        [Required(ErrorMessage = "Courier shipping fee is required.")]
        [Range(0, 10000, ErrorMessage = "Shipping fee must be 0 or greater.")]
        [Display(Name = "Courier Shipping Fee (EGP)")]
        public decimal ShippingFee { get; set; } = 50.0m;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public string? UpdatedByAdminName { get; set; }
    }
}
