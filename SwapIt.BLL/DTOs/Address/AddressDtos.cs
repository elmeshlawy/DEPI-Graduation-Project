using System;

namespace SwapIt.BLL.DTOs.Address
{
    public class AddressDto
    {
        public Guid? Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Governorate { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
    }

    public class AddressSnapshotDto
    {
        public string Label { get; set; } = string.Empty;
        public string Governorate { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
