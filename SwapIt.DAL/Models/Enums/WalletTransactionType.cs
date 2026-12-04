namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Categorizes wallet ledger movements across top-ups, withdrawals, purchases, sales, and refunds.
    /// </summary>
    public enum WalletTransactionType
    {
        TopUp = 1,
        Withdrawal = 2,
        PurchasePayment = 3,
        SaleProceeds = 4,
        Refund = 5
    }
}
