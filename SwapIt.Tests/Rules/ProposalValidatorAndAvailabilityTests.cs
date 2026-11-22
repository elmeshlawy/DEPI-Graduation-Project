using SwapIt.BLL.Common;
using SwapIt.BLL.Rules;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class ProposalValidatorAndAvailabilityTests
    {
        [Fact]
        public void ProposalValidator_SelfSwap_Rejected()
        {
            var userId = Guid.NewGuid();
            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = userId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap
            };
            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = userId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap
            };

            var result = ProposalValidator.Validate(target, offered, userId, 0m);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
        }

        [Fact]
        public void ProposalValidator_InactiveTarget_Rejected()
        {
            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Reserved, // Inactive / reserved
                Type = ListingType.Swap
            };
            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap
            };

            var result = ProposalValidator.Validate(target, offered, proposerId, 0m);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, result.ErrorCode);
        }

        [Fact]
        public void ProposalValidator_CategoryMismatch_Rejected()
        {
            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var allowedCat = Guid.NewGuid();
            var disallowedCat = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap,
                AcceptAnyCategory = false,
                CategoryId = Guid.NewGuid()
            };
            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap,
                CategoryId = disallowedCat
            };

            var result = ProposalValidator.Validate(target, offered, proposerId, 0m, new List<Guid> { allowedCat });
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
        }

        [Fact]
        public void ProposalValidator_MatchingCategory_Succeeds()
        {
            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var sharedCat = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap,
                AcceptAnyCategory = false,
                CategoryId = Guid.NewGuid()
            };
            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                Status = ListingStatus.Active,
                Type = ListingType.Swap,
                CategoryId = sharedCat
            };

            var result = ProposalValidator.Validate(target, offered, proposerId, 0m, new List<Guid> { sharedCat });
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void ListingAvailabilityRules_CanBuy_OwnerCannotBuyOwnItem()
        {
            var ownerId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active,
                Type = ListingType.Sale
            };

            Assert.False(ListingAvailabilityRules.CanBuy(listing, ownerId));
            Assert.True(ListingAvailabilityRules.CanBuy(listing, Guid.NewGuid()));
        }

        [Fact]
        public void ListingAvailabilityRules_CanEdit_DisallowedIfReservedOrSold()
        {
            var ownerId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Reserved
            };

            Assert.False(ListingAvailabilityRules.CanEdit(listing, ownerId));

            listing.Status = ListingStatus.Active;
            Assert.True(ListingAvailabilityRules.CanEdit(listing, ownerId));
        }

        [Fact]
        public void ListingAvailabilityRules_CanDelete_DisallowedIfOpenOrder()
        {
            var ownerId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Status = ListingStatus.Active
            };

            Assert.False(ListingAvailabilityRules.CanDelete(listing, ownerId, hasActiveOrder: true));
            Assert.True(ListingAvailabilityRules.CanDelete(listing, ownerId, hasActiveOrder: false));
        }
    }
}
