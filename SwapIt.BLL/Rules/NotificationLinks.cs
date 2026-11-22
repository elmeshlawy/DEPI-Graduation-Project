using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.Rules
{
    public static class NotificationLinks
    {
        public static string ResolveUrl(NotificationType type, string? relatedEntityType, Guid? relatedEntityId)
        {
            if (!relatedEntityId.HasValue && string.IsNullOrEmpty(relatedEntityType))
            {
                return "/Notifications";
            }

            switch (type)
            {
                case NotificationType.ProposalReceived:
                    return "/Swaps/Received";

                case NotificationType.ProposalAccepted:
                    return relatedEntityId.HasValue
                        ? $"/SwapOrders/Confirm?proposalId={relatedEntityId.Value}"
                        : "/Swaps/Sent";

                case NotificationType.ProposalRejected:
                case NotificationType.ProposalCancelled:
                case NotificationType.ProposalClosed:
                    return "/Swaps/Sent";

                case NotificationType.SwapDetailsConfirmed:
                    return relatedEntityId.HasValue
                        ? $"/SwapOrders/Details/{relatedEntityId.Value}"
                        : "/Swaps/Index";

                case NotificationType.OrderPlaced:
                    if (string.Equals(relatedEntityType, "Sale", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(relatedEntityType, "Seller", StringComparison.OrdinalIgnoreCase))
                    {
                        return relatedEntityId.HasValue ? $"/Sales/Details/{relatedEntityId.Value}" : "/Sales/MySales";
                    }
                    return relatedEntityId.HasValue ? $"/Orders/Details/{relatedEntityId.Value}" : "/Orders/MyPurchases";

                case NotificationType.OrderConfirmed:
                case NotificationType.OrderShipped:
                case NotificationType.OrderDelivered:
                case NotificationType.OrderCompleted:
                case NotificationType.OrderCancelled:
                case NotificationType.OrderStatusChanged:
                    if (string.Equals(relatedEntityType, "SwapOrder", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(relatedEntityType, "Swap", StringComparison.OrdinalIgnoreCase))
                    {
                        return relatedEntityId.HasValue ? $"/SwapOrders/Details/{relatedEntityId.Value}" : "/Swaps/Index";
                    }
                    if (string.Equals(relatedEntityType, "Sale", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(relatedEntityType, "Seller", StringComparison.OrdinalIgnoreCase))
                    {
                        return relatedEntityId.HasValue ? $"/Sales/Details/{relatedEntityId.Value}" : "/Sales/MySales";
                    }
                    return relatedEntityId.HasValue ? $"/Orders/Details/{relatedEntityId.Value}" : "/Orders/MyPurchases";

                case NotificationType.ReviewReceived:
                    return relatedEntityId.HasValue
                        ? $"/Orders/Details/{relatedEntityId.Value}"
                        : "/Account/Profile";

                case NotificationType.ListingDeactivated:
                    return "/Listings/MyListings";

                default:
                    return "/Notifications";
            }
        }
    }
}
