using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    public sealed record DerivedWalletPaymentInfo(
        PaymentStatus Status,
        bool IsWalletManaged,
        string LedgerSummary,
        decimal TotalPaid,
        decimal TotalRefunded,
        decimal TotalSettled);

    /// <summary>
    /// Derives authoritative payment state from succeeded wallet ledger rows
    /// so wallet orders never trust stale or manually-altered payment flags.
    /// </summary>
    public static class WalletPaymentStatusResolver
    {
        public static DerivedWalletPaymentInfo Derive(
            Order order,
            IReadOnlyCollection<WalletTransaction>? orderTransactions)
        {
            if (order.PaymentMethod != PaymentMethod.Wallet)
            {
                return new DerivedWalletPaymentInfo(
                    order.PaymentStatus,
                    IsWalletManaged: false,
                    LedgerSummary: $"{order.PaymentMethod} ({order.PaymentStatus})",
                    TotalPaid: 0m,
                    TotalRefunded: 0m,
                    TotalSettled: 0m);
            }

            var txs = (orderTransactions ?? Array.Empty<WalletTransaction>())
                .Where(t => t.OrderId == order.Id && t.Status == WalletTransactionStatus.Succeeded)
                .ToList();

            var totalPaid = txs
                .Where(t => t.Type == WalletTransactionType.PurchasePayment)
                .Sum(t => t.Amount);
            var paymentCount = txs.Count(t => t.Type == WalletTransactionType.PurchasePayment);

            var totalRefunded = txs
                .Where(t => t.Type == WalletTransactionType.Refund)
                .Sum(t => t.Amount);

            var totalSettled = txs
                .Where(t => t.Type == WalletTransactionType.SaleProceeds)
                .Sum(t => t.Amount);

            if (totalPaid > 0m && totalRefunded >= totalPaid)
            {
                var summary = totalSettled > 0m
                    ? $"Refunded EGP {totalRefunded:N2} after EGP {totalSettled:N2} settlement"
                    : $"Refunded EGP {totalRefunded:N2} to participant wallet(s)";
                return new DerivedWalletPaymentInfo(
                    PaymentStatus.Refunded,
                    IsWalletManaged: true,
                    LedgerSummary: summary,
                    TotalPaid: totalPaid,
                    TotalRefunded: totalRefunded,
                    TotalSettled: totalSettled);
            }

            if (order.Type == OrderType.Sale)
            {
                var expectedTotal = order.TotalAmount ?? ((order.ItemPrice ?? 0m) + (order.ShippingFee ?? 0m));
                if (totalPaid > 0m && (expectedTotal <= 0m || totalPaid >= expectedTotal))
                {
                    var summary = totalSettled > 0m
                        ? $"Paid EGP {totalPaid:N2}; Seller credited EGP {totalSettled:N2}"
                        : $"Paid EGP {totalPaid:N2} (held in escrow)";
                    return new DerivedWalletPaymentInfo(
                        PaymentStatus.Paid,
                        IsWalletManaged: true,
                        LedgerSummary: summary,
                        TotalPaid: totalPaid,
                        TotalRefunded: totalRefunded,
                        TotalSettled: totalSettled);
                }

                return new DerivedWalletPaymentInfo(
                    PaymentStatus.Unpaid,
                    IsWalletManaged: true,
                    LedgerSummary: "No completed buyer wallet debit found",
                    TotalPaid: totalPaid,
                    TotalRefunded: totalRefunded,
                    TotalSettled: totalSettled);
            }

            // Swap order: derived strictly from participant payments in WalletTransactions
            var payingParties = order.OrderParties.Where(p => p.AmountToPay > 0m).ToList();
            var expectedSwapTotal = payingParties.Sum(p => p.AmountToPay);

            if (payingParties.Count > 0 && paymentCount >= payingParties.Count && totalPaid >= expectedSwapTotal)
            {
                var summary = totalSettled > 0m
                    ? $"Paid EGP {totalPaid:N2}; Price difference EGP {totalSettled:N2} settled"
                    : $"Paid EGP {totalPaid:N2} ({paymentCount}/{payingParties.Count} participants)";
                return new DerivedWalletPaymentInfo(
                    PaymentStatus.Paid,
                    IsWalletManaged: true,
                    LedgerSummary: summary,
                    TotalPaid: totalPaid,
                    TotalRefunded: totalRefunded,
                    TotalSettled: totalSettled);
            }

            if (paymentCount > 0)
            {
                return new DerivedWalletPaymentInfo(
                    PaymentStatus.Unpaid,
                    IsWalletManaged: true,
                    LedgerSummary: $"Partial wallet payment ({paymentCount}/{Math.Max(1, payingParties.Count)} participants, EGP {totalPaid:N2})",
                    TotalPaid: totalPaid,
                    TotalRefunded: totalRefunded,
                    TotalSettled: totalSettled);
            }

            return new DerivedWalletPaymentInfo(
                PaymentStatus.Unpaid,
                IsWalletManaged: true,
                LedgerSummary: "Awaiting participant wallet payments",
                TotalPaid: totalPaid,
                TotalRefunded: totalRefunded,
                TotalSettled: totalSettled);
        }
    }
}
