using SwapIt.BLL.Common;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.BLL.Rules
{
    public static class PaymentStatusRules
    {
        public static Result ValidateTransition(PaymentStatus currentStatus, PaymentStatus newStatus, OrderStatus orderStatus)
        {
            if (currentStatus == newStatus)
            {
                return Result.Ok();
            }

            if (currentStatus == PaymentStatus.Unpaid && newStatus == PaymentStatus.Paid)
            {
                return Result.Ok();
            }

            if (currentStatus == PaymentStatus.Paid && newStatus == PaymentStatus.Refunded)
            {
                if (orderStatus != OrderStatus.Cancelled)
                {
                    return Result.Fail(ErrorCode.InvalidOperation, "Payment can only be marked as Refunded for an order that is Cancelled.");
                }

                return Result.Ok();
            }

            return Result.Fail(ErrorCode.InvalidOperation, $"Cannot change payment status from {currentStatus} to {newStatus}. Allowed transitions are Unpaid -> Paid, and Paid -> Refunded (Cancelled orders only).");
        }
    }
}
