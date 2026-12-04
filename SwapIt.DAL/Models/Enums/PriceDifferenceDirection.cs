namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Direction of the swap price difference relative to the target listing owner.
    /// </summary>
    public enum PriceDifferenceDirection
    {
        /// <summary>Even swap — no price difference paid by either party.</summary>
        None = 0,
        /// <summary>Target listing owner offers to pay the difference to the proposer.</summary>
        OwnerPays = 1,
        /// <summary>Target listing owner wants to receive the difference from the proposer.</summary>
        OwnerReceives = 2
    }
}
