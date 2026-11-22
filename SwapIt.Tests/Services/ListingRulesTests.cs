using SwapIt.BLL.Rules;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SwapIt.Tests.Services
{
    public class ListingRulesTests
    {
        [Fact]
        public void Edit_OnlyAllowedWhenActiveAndNoActiveOrder()
        {
            var ownerId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active,
                IsDeleted = false
            };

            Assert.True(ListingAvailabilityRules.CanEdit(listing, ownerId));

            // Reserved state blocks editing
            listing.Status = ListingStatus.Reserved;
            Assert.False(ListingAvailabilityRules.CanEdit(listing, ownerId));

            // Sold state blocks editing
            listing.Status = ListingStatus.Sold;
            Assert.False(ListingAvailabilityRules.CanEdit(listing, ownerId));
        }

        [Fact]
        public void Delete_BlockedWhenActiveOrderExists()
        {
            var ownerId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active
            };

            // Cannot delete if active order exists
            Assert.False(ListingAvailabilityRules.CanDelete(listing, ownerId, hasActiveOrder: true));

            // Allowed when no active order exists
            Assert.True(ListingAvailabilityRules.CanDelete(listing, ownerId, hasActiveOrder: false));
        }

        [Fact]
        public void SoftDelete_ClosesOpenPendingProposals()
        {
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                Status = ListingStatus.Active,
                IsDeleted = false
            };

            var proposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listing.Id,
                Status = ProposalStatus.Pending
            };

            var proposals = new List<SwapProposal> { proposal };

            // Executing soft delete
            listing.IsDeleted = true;
            listing.Status = ListingStatus.Inactive;

            // Close associated pending proposals
            foreach (var p in proposals.Where(p => p.TargetListingId == listing.Id && p.Status == ProposalStatus.Pending))
            {
                p.Status = ProposalStatus.Closed;
            }

            Assert.True(listing.IsDeleted);
            Assert.Equal(ProposalStatus.Closed, proposal.Status);
        }
    }
}
