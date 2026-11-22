using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    public class SwapProposal
    {
        public Guid Id { get; set; }
        public string? Message { get; set; }
        public decimal CashTopUpAtProposal { get; set; } = 0;
        public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
        public string? ResponseReason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }

        // Navigation Properties
        public Guid TargetListingId { get; set; }
        public Listing? TargetListing { get; set; }

        public Guid OfferedListingId { get; set; }
        public Listing? OfferedListing { get; set; }

        public Guid ProposerId { get; set; }
        public ApplicationUser? Proposer { get; set; }
    }
}
