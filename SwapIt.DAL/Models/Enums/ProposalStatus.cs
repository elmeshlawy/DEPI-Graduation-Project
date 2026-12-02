namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Lifecycle states for an item-for-item swap offer proposal (BR-06).
    /// Used by SwapService, SwapProposalRepository, and background expiry workers.
    /// </summary>
    public enum ProposalStatus
    {
        /// <summary>Submitted offer awaiting owner review; both offered items remain Active (BR-06).</summary>
        Pending = 1,
        /// <summary>Target owner accepted; triggers creation of a Swap Order and locks both items (BR-07).</summary>
        Accepted = 2,
        /// <summary>Explicitly declined by target listing owner; proposer may submit a different offer.</summary>
        Rejected = 3,
        /// <summary>Withdrawn by the proposer before owner review or acceptance.</summary>
        Cancelled = 4,
        /// <summary>Automatically closed by the system because one of the items was reserved in another trade (BR-07).</summary>
        Closed = 5,
        /// <summary>Automatically lapsed by background worker after exceeding system TTL without owner action.</summary>
        Expired = 6
    }
}
