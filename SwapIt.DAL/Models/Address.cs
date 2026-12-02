using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents a physical delivery address saved in a user's address book.
    /// Used during checkout and swap confirmation to snapshot delivery destination (BR-17).
    /// </summary>
    public class Address
    {
        public Guid Id { get; set; }
        /// <summary>User-friendly label (e.g., "Home", "Work").</summary>
        public string Label { get; set; } = string.Empty;
        /// <summary>Street line, building number, and apartment.</summary>
        public string Street { get; set; } = string.Empty;
        /// <summary>City or district name.</summary>
        public string City { get; set; } = string.Empty;
        /// <summary>Official Egyptian governorate name (validated against EgyptGovernorates).</summary>
        public string Governorate { get; set; } = string.Empty;
        /// <summary>Local contact phone number used by courier during delivery.</summary>
        public string PhoneNumber { get; set; } = string.Empty;
        /// <summary>Indicates whether this is the user's primary shipping address.</summary>
        public bool IsDefault { get; set; } = false;

        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
