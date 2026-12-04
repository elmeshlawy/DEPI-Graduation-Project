using SwapIt.BLL.Rules;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.PL.ViewModels
{
    public class WalletIndexViewModel
    {
        public decimal AvailableBalance { get; set; }
        public IReadOnlyList<WalletTransactionItemViewModel> Transactions { get; set; } = new List<WalletTransactionItemViewModel>();
    }

    public class WalletTransactionItemViewModel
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

        public bool IsCredit => Type == WalletTransactionType.TopUp ||
                                Type == WalletTransactionType.SaleProceeds ||
                                Type == WalletTransactionType.Refund;
    }

    public class TopUpViewModel
    {
        public decimal AvailableBalance { get; set; }

        [Required(ErrorMessage = "Please choose a test card.")]
        [Display(Name = "Test Card")]
        public string TestCardId { get; set; } = TestCardCatalog.DefaultApprovedCardId;

        [Required(ErrorMessage = "Please enter an amount.")]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between EGP 0.01 and EGP 1,000,000.")]
        [Display(Name = "Top-Up Amount (EGP)")]
        public decimal Amount { get; set; }

        public string? ReturnUrl { get; set; }
        public IReadOnlyList<TestCardOption> TestCards { get; set; } = TestCardCatalog.All;
    }

    public class ReviewTopUpViewModel
    {
        public decimal CurrentBalance { get; set; }
        public decimal NewBalanceAfterTopUp => Math.Round(CurrentBalance + Amount, 2, MidpointRounding.AwayFromZero);

        [Required]
        public string TestCardId { get; set; } = string.Empty;
        public string CardBrand { get; set; } = string.Empty;
        public string CardLast4 { get; set; } = string.Empty;
        public string CardLabel { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 1000000)]
        public decimal Amount { get; set; }

        [Required]
        public string IdempotencyKey { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }

    public class WithdrawViewModel
    {
        public decimal AvailableBalance { get; set; }

        [Required(ErrorMessage = "Please choose a test card.")]
        [Display(Name = "Destination Test Card")]
        public string TestCardId { get; set; } = TestCardCatalog.DefaultApprovedCardId;

        [Required(ErrorMessage = "Please enter a withdrawal amount.")]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between EGP 0.01 and EGP 1,000,000.")]
        [Display(Name = "Withdrawal Amount (EGP)")]
        public decimal Amount { get; set; }

        [Required]
        public string IdempotencyKey { get; set; } = string.Empty;

        public IReadOnlyList<TestCardOption> TestCards { get; set; } = TestCardCatalog.All;
    }
}
