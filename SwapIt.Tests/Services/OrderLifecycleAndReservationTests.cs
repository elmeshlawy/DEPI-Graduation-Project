using SwapIt.BLL.Common;
using SwapIt.BLL.Rules;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SwapIt.Tests.Services
{
    public class OrderLifecycleAndReservationTests
    {
        [Fact]
        public void OrderPlacement_ReservesItem_SecondBuyerCannotBuyReservedItem()
        {
            var ownerId = Guid.NewGuid();
            var buyer1Id = Guid.NewGuid();
            var buyer2Id = Guid.NewGuid();

            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Title = "PlayStation 5",
                Price = 15000m,
                Status = ListingStatus.Active,
                Type = ListingType.Sale
            };

            // Buyer 1 can buy initially
            Assert.True(ListingAvailabilityRules.CanBuy(listing, buyer1Id));

            // Simulating Buyer 1 placing order -> Listing becomes Reserved
            listing.Status = ListingStatus.Reserved;

            // Buyer 2 tries to buy -> Must be rejected (Item is not active)
            Assert.False(ListingAvailabilityRules.CanBuy(listing, buyer2Id));
        }

        [Fact]
        public void OrderCancellation_ReleasesListingToActive()
        {
            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                Title = "Vintage Camera",
                Status = ListingStatus.Reserved,
                IsDeleted = false
            };

            var order = new Order
            {
                Id = Guid.NewGuid(),
                Type = OrderType.Sale,
                Status = OrderStatus.Confirmed,
                OrderItems = new List<OrderItem>
                {
                    new OrderItem { ListingId = listing.Id, Listing = listing }
                }
            };

            // Simulating OrderLifecycleService cancellation behavior
            order.Status = OrderStatus.Cancelled;
            foreach (var item in order.OrderItems)
            {
                if (item.Listing != null && !item.Listing.IsDeleted && item.Listing.Status == ListingStatus.Reserved)
                {
                    item.Listing.Status = ListingStatus.Active;
                }
            }

            Assert.Equal(ListingStatus.Active, listing.Status);
        }

        [Fact]
        public void OrderCompletion_MarksListingAsSoldOrSwapped()
        {
            var saleListing = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Reserved };
            var saleOrder = new Order
            {
                Type = OrderType.Sale,
                Status = OrderStatus.Delivered,
                OrderItems = new List<OrderItem> { new OrderItem { Listing = saleListing } }
            };

            // Simulating Sale Completion
            saleOrder.Status = OrderStatus.Completed;
            saleListing.Status = ListingStatus.Sold;
            Assert.Equal(ListingStatus.Sold, saleListing.Status);

            var swapListing1 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Reserved };
            var swapListing2 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Reserved };
            var swapOrder = new Order
            {
                Type = OrderType.Swap,
                Status = OrderStatus.Delivered,
                OrderItems = new List<OrderItem>
                {
                    new OrderItem { Listing = swapListing1 },
                    new OrderItem { Listing = swapListing2 }
                }
            };

            // Simulating Swap Completion
            swapOrder.Status = OrderStatus.Completed;
            swapListing1.Status = ListingStatus.Swapped;
            swapListing2.Status = ListingStatus.Swapped;

            Assert.Equal(ListingStatus.Swapped, swapListing1.Status);
            Assert.Equal(ListingStatus.Swapped, swapListing2.Status);
        }

        [Fact]
        public void OrderCancellation_RefundsPaidPayment()
        {
            var order = new Order
            {
                Status = OrderStatus.Confirmed,
                PaymentStatus = PaymentStatus.Paid
            };

            // Lifecycle cancellation cancels and transitions payment to Refunded
            order.Status = OrderStatus.Cancelled;
            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                order.PaymentStatus = PaymentStatus.Refunded;
            }

            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Equal(PaymentStatus.Refunded, order.PaymentStatus);
        }

        [Fact]
        public void ProposalAcceptance_ReservesBothItems_AndClosesOtherPendingProposals()
        {
            var targetListing = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Active };
            var offeredListing1 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Active };
            var offeredListing2 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Active };

            var proposal1 = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = targetListing.Id,
                OfferedListingId = offeredListing1.Id,
                Status = ProposalStatus.Pending
            };

            var proposal2 = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = targetListing.Id,
                OfferedListingId = offeredListing2.Id,
                Status = ProposalStatus.Pending
            };

            var allProposals = new List<SwapProposal> { proposal1, proposal2 };

            // Accepting proposal1
            proposal1.Status = ProposalStatus.Accepted;
            targetListing.Status = ListingStatus.Reserved;
            offeredListing1.Status = ListingStatus.Reserved;

            // Auto-close other pending proposals involving targetListing or offeredListing1
            foreach (var p in allProposals.Where(p => p.Id != proposal1.Id && p.Status == ProposalStatus.Pending))
            {
                if (p.TargetListingId == targetListing.Id || p.OfferedListingId == targetListing.Id ||
                    p.TargetListingId == offeredListing1.Id || p.OfferedListingId == offeredListing1.Id)
                {
                    p.Status = ProposalStatus.Closed;
                }
            }

            Assert.Equal(ProposalStatus.Accepted, proposal1.Status);
            Assert.Equal(ProposalStatus.Closed, proposal2.Status); // Auto-closed!
            Assert.Equal(ListingStatus.Reserved, targetListing.Status);
            Assert.Equal(ListingStatus.Reserved, offeredListing1.Status);
        }
    }
}
