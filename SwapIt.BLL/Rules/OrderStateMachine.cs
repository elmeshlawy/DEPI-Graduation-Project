using SwapIt.BLL.Common;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    public class OrderStateMachine : IOrderStateMachine
    {
        private static readonly Dictionary<(OrderType, OrderStatus), List<OrderStatus>> AllowedTransitions = new()
        {
            // Sale Order Transitions
            { (OrderType.Sale, OrderStatus.Pending), new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled } },
            { (OrderType.Sale, OrderStatus.Confirmed), new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled } },
            { (OrderType.Sale, OrderStatus.Shipped), new List<OrderStatus> { OrderStatus.Delivered, OrderStatus.Cancelled } },
            { (OrderType.Sale, OrderStatus.Delivered), new List<OrderStatus> { OrderStatus.Completed, OrderStatus.Cancelled } },

            // Swap Order Transitions
            { (OrderType.Swap, OrderStatus.AwaitingConfirmation), new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled } },
            { (OrderType.Swap, OrderStatus.Confirmed), new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled } },
            { (OrderType.Swap, OrderStatus.Shipped), new List<OrderStatus> { OrderStatus.Delivered, OrderStatus.Cancelled } },
            { (OrderType.Swap, OrderStatus.Delivered), new List<OrderStatus> { OrderStatus.Completed, OrderStatus.Cancelled } }
        };

        public bool CanTransition(OrderType type, OrderStatus from, OrderStatus to)
        {
            if (from == to) return false;

            if (AllowedTransitions.TryGetValue((type, from), out var targets))
            {
                return targets.Contains(to);
            }

            return false;
        }

        public IReadOnlyList<OrderStatus> GetAllowedNext(OrderType type, OrderStatus from, string? actorRole = null)
        {
            if (!AllowedTransitions.TryGetValue((type, from), out var targets))
            {
                return Array.Empty<OrderStatus>();
            }

            if (string.IsNullOrWhiteSpace(actorRole))
            {
                return targets;
            }

            if (actorRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Admins handle dispatch/delivery/cancellation only; participants must confirm order/receipt
                return targets
                    .Where(t => t != OrderStatus.Confirmed && t != OrderStatus.Completed)
                    .ToList();
            }

            var allowed = new List<OrderStatus>();

            foreach (var target in targets)
            {
                if (target == OrderStatus.Cancelled)
                {
                    // Buyer can cancel Pending/Confirmed
                    // Seller can cancel/reject Pending/Confirmed
                    // Swap parties can cancel AwaitingConfirmation/Confirmed
                    if (from == OrderStatus.Pending || from == OrderStatus.AwaitingConfirmation || from == OrderStatus.Confirmed)
                    {
                        allowed.Add(target);
                    }
                }
                else if (target == OrderStatus.Confirmed)
                {
                    if (type == OrderType.Sale && actorRole.Equals("Seller", StringComparison.OrdinalIgnoreCase) && from == OrderStatus.Pending)
                    {
                        allowed.Add(target);
                    }
                    else if (type == OrderType.Swap && from == OrderStatus.AwaitingConfirmation)
                    {
                        allowed.Add(target);
                    }
                }
                else if (target == OrderStatus.Completed)
                {
                    // Buyer confirms receipt in Delivered state
                    // Swap parties confirm receipt in Delivered state
                    if (from == OrderStatus.Delivered && (type != OrderType.Sale || actorRole.Equals("Buyer", StringComparison.OrdinalIgnoreCase)))
                    {
                        allowed.Add(target);
                    }
                }
                else if (target == OrderStatus.Shipped || target == OrderStatus.Delivered)
                {
                    // Only Admin can ship or mark delivered
                    if (actorRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        allowed.Add(target);
                    }
                }
            }

            return allowed;
        }

        public Result ValidateTransition(
            OrderType type,
            OrderStatus from,
            OrderStatus to,
            string actorRole,
            bool hasReason,
            bool hasCourierInfo)
        {
            if (!CanTransition(type, from, to))
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot transition {type} order from {from} to {to}.");
            }

            var isAdmin = actorRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);

            if (isAdmin && to == OrderStatus.Confirmed)
            {
                return Result.Fail(ErrorCode.Unauthorized, "Only the seller or both swap participants can confirm an order.");
            }

            if (!isAdmin && type == OrderType.Sale &&
                ((to == OrderStatus.Confirmed && !actorRole.Equals("Seller", StringComparison.OrdinalIgnoreCase)) ||
                 (to == OrderStatus.Completed && !actorRole.Equals("Buyer", StringComparison.OrdinalIgnoreCase))))
                return Result.Fail(ErrorCode.Unauthorized, "This action requires the other party to the sale.");

            if (to == OrderStatus.Completed)
            {
                if (isAdmin)
                {
                    return Result.Fail(ErrorCode.Unauthorized, "Administrators cannot mark orders as Completed. Completion requires participant receipt confirmation.");
                }

                if (from != OrderStatus.Delivered)
                {
                    return Result.Fail(ErrorCode.InvalidOperation, "Order can only be completed after being delivered.");
                }
            }

            if (to == OrderStatus.Shipped)
            {
                if (!isAdmin)
                {
                    return Result.Fail(ErrorCode.Unauthorized, "Only an administrator can dispatch and mark an order as shipped.");
                }

                if (!hasCourierInfo)
                {
                    return Result.Fail(ErrorCode.ValidationError, "Courier name and tracking number are required before marking an order as shipped.");
                }
            }

            if (to == OrderStatus.Cancelled)
            {
                if (isAdmin && !hasReason)
                {
                    return Result.Fail(ErrorCode.ValidationError, "A cancellation reason is required for administrative cancellation.");
                }

                if (!isAdmin && from != OrderStatus.Pending && from != OrderStatus.AwaitingConfirmation && from != OrderStatus.Confirmed)
                {
                    return Result.Fail(ErrorCode.InvalidOperation, "Orders cannot be cancelled once they have been shipped.");
                }
            }

            if (to == OrderStatus.Delivered && !isAdmin)
            {
                return Result.Fail(ErrorCode.Unauthorized, "Only an administrator can update order status to delivered.");
            }

            return Result.Ok();
        }
    }
}
