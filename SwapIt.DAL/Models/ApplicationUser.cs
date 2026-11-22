using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace SwapIt.DAL.Models
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string FullName { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
        public bool IsBlocked { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigations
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

        // Legacy compatibility helpers
        [NotMapped]
        public Address? Address => Addresses?.FirstOrDefault(a => a.IsDefault) ?? Addresses?.FirstOrDefault();

        [NotMapped]
        public Review? Review => ReviewsReceived?.FirstOrDefault();
    }
}
