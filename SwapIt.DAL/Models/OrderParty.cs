using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    public class OrderParty
    {
        public Guid Id { get; set; }
        public PartyRole Role { get; set; }

        // Address Snapshot per party
        public string? AddressLabel { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Street { get; set; }
        public string? City { get; set; }
        public string? Governorate { get; set; }

        // Fee Snapshot per party
        public decimal PlatformFee { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal AmountToPay { get; set; }
        public decimal AmountToReceive { get; set; }

        // Confirmation flags
        public bool DetailsConfirmed { get; set; } = false;
        public bool ReceiptConfirmed { get; set; } = false;

        // Navigations
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
