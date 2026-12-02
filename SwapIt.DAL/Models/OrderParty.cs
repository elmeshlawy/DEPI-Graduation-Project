using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents one participating party in an order (Buyer, Seller, Owner, or Proposer).
    /// Stores the party's delivery address snapshot and fee obligations (BR-08, BR-09, BR-10, BR-17).
    /// </summary>
    public class OrderParty
    {
        public Guid Id { get; set; }
        /// <summary>Party role in this transaction (Buyer, Seller, Owner, Proposer) (BR-09, BR-10).</summary>
        public PartyRole Role { get; set; }

        // Address Snapshot per party (captures shipping destination at checkout/confirmation) (BR-17)
        /// <summary>Address label snapshot (e.g. "Home").</summary>
        public string? AddressLabel { get; set; }
        /// <summary>Contact phone number snapshot for courier delivery.</summary>
        public string? PhoneNumber { get; set; }
        /// <summary>Street address line snapshot.</summary>
        public string? Street { get; set; }
        /// <summary>City snapshot.</summary>
        public string? City { get; set; }
        /// <summary>Governorate snapshot.</summary>
        public string? Governorate { get; set; }

        // Fee Snapshot per party (immutable record of financial obligations) (BR-08)
        /// <summary>Platform fee charged to this party (swap flat fee or sale commission) (BR-09, BR-10).</summary>
        public decimal PlatformFee { get; set; }
        /// <summary>Shipping fee allocated to this party (BR-09, BR-10).</summary>
        public decimal ShippingFee { get; set; }
        /// <summary>Total net money this party must pay for this transaction.</summary>
        public decimal AmountToPay { get; set; }
        /// <summary>Net payout this party is entitled to receive (e.g., seller payout in sales) (BR-09).</summary>
        public decimal AmountToReceive { get; set; }

        // Confirmation flags (used in Swap two-phase flow: DetailsConfirmed -> ReceiptConfirmed)
        /// <summary>True when this party has confirmed their delivery address and shipping details.</summary>
        public bool DetailsConfirmed { get; set; } = false;
        /// <summary>True when this party has received and inspected the counterpart's item.</summary>
        public bool ReceiptConfirmed { get; set; } = false;

        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
