using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents an offer to trade an owned item for another user's listing (BR-06, BR-07).
    /// Proposer offers an Active listing plus optional cash top-up. Both items remain Active until acceptance.
    /// </summary>
    public class SwapProposal
    {
        public Guid Id { get; set; }
        /// <summary>Optional message from the proposer explaining the trade offer.</summary>
        public string? Message { get; set; }
        /// <summary>Snapshot of cash top-up magnitude at proposal creation time (BR-06, BR-10).</summary>
        public decimal CashTopUpAtProposal { get; set; } = 0;
        /// <summary>
        /// Direction of the swap price difference relative to the target listing owner.
        /// Null on legacy proposals preserves historical meaning (CashTopUpAtProposal &gt; 0 means OwnerReceives).
        /// </summary>
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }
        /// <summary>Current proposal status: Pending, Accepted, Rejected, Cancelled, Closed, Expired (BR-06, BR-07).</summary>
        public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
        /// <summary>Optional reason provided when the proposal is rejected or cancelled.</summary>
        public string? ResponseReason { get; set; }
        /// <summary>UTC timestamp when the proposal was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        /// <summary>UTC timestamp when the proposal was accepted, rejected, or cancelled.</summary>
        public DateTime? RespondedAt { get; set; }

        // Navigation Properties
        /// <summary>Target listing desired by the proposer.</summary>
        public Guid TargetListingId { get; set; }
        public Listing? TargetListing { get; set; }

        /// <summary>Listing offered in exchange by the proposer.</summary>
        public Guid OfferedListingId { get; set; }
        public Listing? OfferedListing { get; set; }

        /// <summary>User who created and sent the proposal (BR-05: cannot be target owner).</summary>
        public Guid ProposerId { get; set; }
        public ApplicationUser? Proposer { get; set; }
    }
}
