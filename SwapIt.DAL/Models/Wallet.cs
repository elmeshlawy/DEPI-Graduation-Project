using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Stores the marketplace wallet balance for a registered user.
    /// Enforces optimistic concurrency via RowVersion so concurrent debits cannot double-spend funds.
    /// </summary>
    public class Wallet
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }

        /// <summary>Available balance in EGP. Must remain non-negative.</summary>
        public decimal Balance { get; set; } = 0m;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public ICollection<WalletTransaction> Transactions { get; set; } = new List<WalletTransaction>();
    }
}
