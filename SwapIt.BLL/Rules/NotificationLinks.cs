using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.Rules
{
    public static class NotificationLinks
    {
        public static string ResolveUrl(NotificationType type, string? relatedEntityType, Guid? relatedEntityId)
        {
            if (type == NotificationType.OrderStatusChanged && relatedEntityType == "Listing")
            {
                return relatedEntityId.HasValue ? $"/Listings/Details/{relatedEntityId}" : "/Listings/MyListings";
            }

            switch (type)
            {
                case NotificationType.ProposalCancelled:
                    return "/Swaps/Received";

                case NotificationType.ProposalReceived:
                    return relatedEntityId.HasValue
                        ? $"/Swaps/Deal?proposalId={relatedEntityId.Value}"
                        : "/Swaps/Received";

                case NotificationType.ProposalAccepted:
                    if (!relatedEntityId.HasValue)
                    {
                        return "/Swaps/Sent";
                    }
                    if (string.Equals(relatedEntityType, "SwapOrder", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(relatedEntityType, "Order", StringComparison.OrdinalIgnoreCase))
                    {
                        return $"/SwapOrders/Confirm?id={relatedEntityId.Value}";
                    }
                    return $"/SwapOrders/Confirm?proposalId={relatedEntityId.Value}";

                case NotificationType.ProposalRejected:
                    return "/Swaps/Sent";

                case NotificationType.ProposalClosed:
                    return relatedEntityId.HasValue
                        ? $"/Swaps/Deal?proposalId={relatedEntityId.Value}"
                        : "/Swaps/Sent";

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
                    return relatedEntityType == "User" && relatedEntityId.HasValue
                        ? $"/Users/Profile/{relatedEntityId.Value}"
                        : "/Account/Profile";

                case NotificationType.ListingDeactivated:
                    return "/Listings/MyListings";

                default:
                    return "/Notifications";
            }
        }
    }
}
