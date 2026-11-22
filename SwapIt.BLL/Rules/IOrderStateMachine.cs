using SwapIt.BLL.Common;
using SwapIt.DAL.Models.Enums;
using System.Collections.Generic;

namespace SwapIt.BLL.Rules
{
    public interface IOrderStateMachine
    {
        bool CanTransition(OrderType type, OrderStatus from, OrderStatus to);
        IReadOnlyList<OrderStatus> GetAllowedNext(OrderType type, OrderStatus from, string? actorRole = null);
        Result ValidateTransition(OrderType type, OrderStatus from, OrderStatus to, string actorRole, bool hasReason, bool hasCourierInfo);
    }
}
