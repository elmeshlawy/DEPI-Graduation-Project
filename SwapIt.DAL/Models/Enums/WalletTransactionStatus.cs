namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Settlement outcome of a wallet ledger entry.
    /// </summary>
    public enum WalletTransactionStatus
    {
        Succeeded = 1,
        Declined = 2,
        Failed = 3
    }
}
