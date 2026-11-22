namespace SwapIt.DAL.Models.Enums
{
    public enum OrderStatus
    {
        Pending = 1,
        AwaitingConfirmation = 2,
        Confirmed = 3,
        Shipped = 4,
        Delivered = 5,
        Completed = 6,
        Cancelled = 7
    }
}
