using SwapIt.BLL.Rules;
using SwapIt.DAL.Models.Enums;
using Xunit;

namespace SwapIt.Tests.Rules;

public class NotificationLinksTests
{
    [Theory]
    [InlineData(NotificationType.ProposalCancelled, "SwapProposal", "/Swaps/Received")]
    [InlineData(NotificationType.ProposalRejected, "SwapProposal", "/Swaps/Sent")]
    [InlineData(NotificationType.OrderPlaced, "Sale", "/Sales/Details/{0}")]
    [InlineData(NotificationType.OrderCancelled, "SwapOrder", "/SwapOrders/Details/{0}")]
    [InlineData(NotificationType.OrderStatusChanged, "Listing", "/Listings/Details/{0}")]
    [InlineData(NotificationType.ReviewReceived, "User", "/Users/Profile/{0}")]
    public void ResolvesDestinationForRecipient(NotificationType type, string entity, string expected)
    {
        var id = Guid.NewGuid();
        Assert.Equal(string.Format(expected, id), NotificationLinks.ResolveUrl(type, entity, id));
    }
}
