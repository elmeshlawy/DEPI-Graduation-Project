using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Wallet
{
    public class WalletSummaryDto
    {
        public Guid WalletId { get; set; }
        public decimal AvailableBalance { get; set; }
        public IReadOnlyList<WalletTransactionDto> Transactions { get; set; } = new List<WalletTransactionDto>();
    }

    public class WalletTransactionDto
    {
        public Guid Id { get; set; }
        public WalletTransactionType Type { get; set; }
        public WalletTransactionStatus Status { get; set; }
        public decimal Amount { get; set; }
        public decimal BalanceAfter { get; set; }
        public string Reference { get; set; } = string.Empty;
        public Guid? OrderId { get; set; }
        public string? OrderNumber { get; set; }
        public OrderType? OrderType { get; set; }
        public string? CardBrand { get; set; }
        public string? CardLast4 { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class WalletCardOperationDto
    {
        public string TestCardId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? IdempotencyKey { get; set; }
    }

    public class WalletOperationResultDto
    {
        public decimal NewBalance { get; set; }
        public WalletTransactionDto Transaction { get; set; } = new();
    }
}
