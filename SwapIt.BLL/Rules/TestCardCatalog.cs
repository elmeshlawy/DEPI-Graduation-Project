using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    public sealed record TestCardOption(
        string Id,
        string Brand,
        string Last4,
        string Label,
        bool ChargeSucceeds,
        bool PayoutSucceeds,
        string? FailureReason = null);

    /// <summary>
    /// Catalog of clearly labeled simulated test cards for prototype top-ups and withdrawals.
    /// Never collects real card numbers or CVVs.
    /// </summary>
    public static class TestCardCatalog
    {
        public const string DefaultApprovedCardId = "visa-4242";
        public const string ApprovedMastercardId = "mc-5555";
        public const string DeclinedCardId = "visa-0002";
        public const string FailedPayoutCardId = "mc-9999";

        public static IReadOnlyList<TestCardOption> All { get; } = new[]
        {
            new TestCardOption(
                DefaultApprovedCardId,
                "Visa",
                "4242",
                "Test Visa •••• 4242 (Approved)",
                ChargeSucceeds: true,
                PayoutSucceeds: true),
            new TestCardOption(
                ApprovedMastercardId,
                "Mastercard",
                "5555",
                "Test Mastercard •••• 5555 (Approved)",
                ChargeSucceeds: true,
                PayoutSucceeds: true),
            new TestCardOption(
                DeclinedCardId,
                "Visa",
                "0002",
                "Test Visa •••• 0002 (Simulated Declined)",
                ChargeSucceeds: false,
                PayoutSucceeds: false,
                FailureReason: "The simulated card was declined by the card issuer."),
            new TestCardOption(
                FailedPayoutCardId,
                "Mastercard",
                "9999",
                "Test Mastercard •••• 9999 (Simulated Failed Payout)",
                ChargeSucceeds: true,
                PayoutSucceeds: false,
                FailureReason: "The simulated payout was rejected by the receiving bank.")
        };

        public static TestCardOption? FindById(string? cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
                return null;

            return All.FirstOrDefault(c => c.Id.Equals(cardId.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
