namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Tracks financial settlement status of an order party or transaction.
    /// Used by PaymentStatusRules to determine if funds are pending, collected, or reversed.
    /// </summary>
    public enum PaymentStatus
    {
        /// <summary>Payment has not yet been collected (standard for CashOnDelivery until delivered).</summary>
        Unpaid = 1,
        /// <summary>Payment was collected successfully (online payment or cash on delivery collected).</summary>
        Paid = 2,
        /// <summary>Payment was returned to the buyer/swapper following order cancellation (BR-13).</summary>
        Refunded = 3
    }
}
