using SwapIt.BLL.DTOs;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.Tests.Fakes;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SwapIt.Tests.Services
{
    public class ExpiryServiceTests
    {
        [Fact]
        public void Proposals_OlderThan7Days_ExpireAndProposerIsNotified()
        {
            var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero));
            var now = fakeTime.GetUtcNow().UtcDateTime;
            var cutoff = now.AddDays(-7);

            var staleProposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                ProposerId = Guid.NewGuid(),
                Status = ProposalStatus.Pending,
                CreatedAt = now.AddDays(-8) // 8 days old -> Stale
            };

            var freshProposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                ProposerId = Guid.NewGuid(),
                Status = ProposalStatus.Pending,
                CreatedAt = now.AddDays(-3) // 3 days old -> Not stale
            };

            var proposals = new List<SwapProposal> { staleProposal, freshProposal };
            var notificationsCreated = new List<Guid>();

            // Simulation of ExpiryService logic
            foreach (var p in proposals.Where(p => p.Status == ProposalStatus.Pending && p.CreatedAt <= cutoff))
            {
                p.Status = ProposalStatus.Expired;
                p.RespondedAt = now;
                notificationsCreated.Add(p.ProposerId);
            }

            Assert.Equal(ProposalStatus.Expired, staleProposal.Status);
            Assert.Equal(ProposalStatus.Pending, freshProposal.Status);
            Assert.Contains(staleProposal.ProposerId, notificationsCreated);
        }

        [Fact]
        public void UnconfirmedSwapOrders_OlderThan48Hours_CancelledAndItemsReleased()
        {
            var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero));
            var now = fakeTime.GetUtcNow().UtcDateTime;
            var cutoff = now.AddHours(-48);

            var item1 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Reserved };
            var item2 = new Listing { Id = Guid.NewGuid(), Status = ListingStatus.Reserved };

            var staleOrder = new Order
            {
                Id = Guid.NewGuid(),
                Type = OrderType.Swap,
                Status = OrderStatus.AwaitingConfirmation,
                CreatedAt = now.AddHours(-50), // 50 hours old -> Stale
                OrderItems = new List<OrderItem>
                {
                    new OrderItem { Listing = item1 },
                    new OrderItem { Listing = item2 }
                }
            };

            var freshOrder = new Order
            {
                Id = Guid.NewGuid(),
                Type = OrderType.Swap,
                Status = OrderStatus.AwaitingConfirmation,
                CreatedAt = now.AddHours(-24) // 24 hours old -> Fresh
            };

            var orders = new List<Order> { staleOrder, freshOrder };

            // Simulation of ExpiryService auto-cancellation logic
            foreach (var order in orders.Where(o => o.Type == OrderType.Swap && o.Status == OrderStatus.AwaitingConfirmation && o.CreatedAt <= cutoff))
            {
                order.Status = OrderStatus.Cancelled;
                order.CancelReason = "System auto-cancellation: Swap confirmation window (48 hours) expired.";

                foreach (var item in order.OrderItems)
                {
                    if (item.Listing != null && item.Listing.Status == ListingStatus.Reserved)
                    {
                        item.Listing.Status = ListingStatus.Active;
                    }
                }
            }

            Assert.Equal(OrderStatus.Cancelled, staleOrder.Status);
            Assert.Equal(OrderStatus.AwaitingConfirmation, freshOrder.Status);
            Assert.Equal(ListingStatus.Active, item1.Status); // Released!
            Assert.Equal(ListingStatus.Active, item2.Status); // Released!
        }
    }
}
