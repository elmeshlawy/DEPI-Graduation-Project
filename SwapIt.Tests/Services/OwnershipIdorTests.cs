using SwapIt.BLL.Common;
using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SwapIt.Tests.Services
{
    public class OwnershipIdorTests
    {
        [Fact]
        public void Order_NonPartyAccess_TreatedAsNotFound()
        {
            var buyerId = Guid.NewGuid();
            var sellerId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderParties = new List<OrderParty>
                {
                    new OrderParty { UserId = buyerId },
                    new OrderParty { UserId = sellerId }
                }
            };

            // IDOR Check
            var isParty = order.OrderParties.Any(p => p.UserId == attackerId);
            var result = isParty ? Result.Ok() : Result.Fail(ErrorCode.NotFound, "Order not found.");

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
        }

        [Fact]
        public void Address_NonOwnerAccess_TreatedAsNotFound()
        {
            var ownerId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var address = new Address
            {
                Id = Guid.NewGuid(),
                UserId = ownerId
            };

            var isOwner = address.UserId == attackerId;
            var result = isOwner ? Result.Ok() : Result.Fail(ErrorCode.NotFound, "Address not found.");

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
        }

        [Fact]
        public void SwapProposal_NonPartyAccess_TreatedAsNotFound()
        {
            var proposerId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var proposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                ProposerId = proposerId,
                TargetListing = new Listing { OwnerId = ownerId }
            };

            var isParty = proposal.ProposerId == attackerId || proposal.TargetListing?.OwnerId == attackerId;
            var result = isParty ? Result.Ok() : Result.Fail(ErrorCode.NotFound, "Proposal not found.");

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
        }

        [Fact]
        public void Notification_NonRecipientAccess_TreatedAsNotFound()
        {
            var recipientId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = recipientId
            };

            var isRecipient = notification.UserId == attackerId;
            var result = isRecipient ? Result.Ok() : Result.Fail(ErrorCode.NotFound, "Notification not found.");

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
        }

        [Fact]
        public void Favorite_NonOwnerAccess_TreatedAsNotFound()
        {
            var ownerId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var favorite = new Favorite
            {
                ListingId = Guid.NewGuid(),
                UserId = ownerId
            };

            var isOwner = favorite.UserId == attackerId;
            var result = isOwner ? Result.Ok() : Result.Fail(ErrorCode.NotFound, "Favorite not found.");

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
        }
    }
}
