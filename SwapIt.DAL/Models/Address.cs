using System;

namespace SwapIt.DAL.Models
{
    public class Address
    {
        public Guid Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Governorate { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsDefault { get; set; } = false;

        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
