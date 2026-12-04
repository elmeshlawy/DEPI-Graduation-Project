using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Immutable ledger record for every wallet top-up, withdrawal, purchase payment, sale proceeds, and refund.
    /// </summary>
    public class WalletTransaction
    {
        public Guid Id { get; set; }

        public Guid WalletId { get; set; }
        public Wallet? Wallet { get; set; }

        public WalletTransactionType Type { get; set; }
        public WalletTransactionStatus Status { get; set; }

        public decimal Amount { get; set; }
        public decimal BalanceAfter { get; set; }

        public string Reference { get; set; } = string.Empty;
        public string? IdempotencyKey { get; set; }

        public Guid? OrderId { get; set; }
        public Order? Order { get; set; }

        public string? CardBrand { get; set; }
        public string? CardLast4 { get; set; }
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
