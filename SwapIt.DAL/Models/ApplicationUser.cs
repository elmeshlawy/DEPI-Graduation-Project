using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Custom identity user extending ASP.NET Core Identity with marketplace profile data.
    /// Represents registered platform members, sellers, swappers, and administrators (BR-16, BR-17).
    /// </summary>
    public class ApplicationUser : IdentityUser<Guid>
    {
        /// <summary>Public display name shown on listings and reviews (BR-17).</summary>
        public string FullName { get; set; } = string.Empty;
        /// <summary>Relative web path to uploaded avatar image, or null for default avatar.</summary>
        public string? AvatarPath { get; set; }
        /// <summary>Security lock flag set by admin; blocked users cannot log in, list, or trade (BR-16).</summary>
        public bool IsBlocked { get; set; } = false;
        /// <summary>UTC timestamp when the user registered.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<Report> Reports { get; set; } = new List<Report>();
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
        public ICollection<Address> Addresses { get; set; } = new List<Address>();
        public ICollection<FeeSettings> FeeSettings { get; set; } = new List<FeeSettings>();
        public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
        public ICollection<Review> ReviewsGiven { get; set; } = new List<Review>();
        public ICollection<OrderParty> OrdersParties { get; set; } = new List<OrderParty>();
        public ICollection<SwapProposal> SwapProposals { get; set; } = new List<SwapProposal>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<Listing> Lists { get; set; } = new List<Listing>();
        public Wallet? Wallet { get; set; }

        // Legacy compatibility helpers
        [NotMapped]
        public Address? Address => Addresses?.FirstOrDefault(a => a.IsDefault) ?? Addresses?.FirstOrDefault();

        [NotMapped]
        public Review? Review => ReviewsReceived?.FirstOrDefault();
    }
}
