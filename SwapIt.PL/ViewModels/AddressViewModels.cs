using System;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.PL.ViewModels
{
    public class AddressFormViewModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Address label is required (e.g. Home, Office).")]
        [StringLength(50, ErrorMessage = "Label cannot exceed 50 characters.")]
        [Display(Name = "Address Label")]
        public string Label { get; set; } = string.Empty;

        [Required(ErrorMessage = "Governorate is required.")]
        [Display(Name = "Governorate")]
        public string Governorate { get; set; } = string.Empty;

        [Required(ErrorMessage = "City / District is required.")]
        [StringLength(100, ErrorMessage = "City cannot exceed 100 characters.")]
        [Display(Name = "City / District")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Street details and building number are required.")]
        [StringLength(200, ErrorMessage = "Street details cannot exceed 200 characters.")]
        [Display(Name = "Street Address & Building / Apt")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact phone number is required.")]
        [RegularExpression(@"^(\+201|00201|01)[0125][0-9]{8}$", ErrorMessage = "Please enter a valid Egyptian phone number.")]
        [Display(Name = "Delivery Contact Phone")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Set as default shipping address")]
        public bool IsDefault { get; set; }
    }
}
