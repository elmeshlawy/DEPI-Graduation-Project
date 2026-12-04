using SwapIt.BLL.Common;
using SwapIt.BLL.Rules;
using SwapIt.DAL.Models.Enums;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class OrderStateMachineTests
    {
        private readonly OrderStateMachine _stateMachine = new();

        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, "Buyer")]
        [InlineData(OrderStatus.Delivered, OrderStatus.Completed, "Seller")]
        public void Sale_OnlyTheResponsiblePartyCanConfirm(OrderStatus from, OrderStatus to, string role)
        {
            var result = _stateMachine.ValidateTransition(OrderType.Sale, from, to, role, false, false);
            Assert.Equal(ErrorCode.Unauthorized, result.ErrorCode);
            Assert.DoesNotContain(to, _stateMachine.GetAllowedNext(OrderType.Sale, from, role));
        }

        [Fact]
        public void Sale_ValidForwardLifecycle_Succeeds()
        {
            // Pending -> Confirmed
            var r1 = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Pending, OrderStatus.Confirmed, "Seller", false, false);
            Assert.True(r1.IsSuccess);

            // Confirmed -> Shipped (requires Admin and courier info)
            var r2 = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Confirmed, OrderStatus.Shipped, "Admin", false, true);
            Assert.True(r2.IsSuccess);

            // Shipped -> Delivered
            var r3 = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Shipped, OrderStatus.Delivered, "Admin", false, true);
            Assert.True(r3.IsSuccess);

            // Delivered -> Completed (Buyer confirms receipt)
            var r4 = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Delivered, OrderStatus.Completed, "Buyer", false, false);
            Assert.True(r4.IsSuccess);
        }

        [Fact]
        public void Swap_ValidForwardLifecycle_Succeeds()
        {
            // AwaitingConfirmation -> Confirmed
            var r1 = _stateMachine.ValidateTransition(OrderType.Swap, OrderStatus.AwaitingConfirmation, OrderStatus.Confirmed, "User", false, false);
            Assert.True(r1.IsSuccess);

            // Confirmed -> Shipped (Admin + courier)
            var r2 = _stateMachine.ValidateTransition(OrderType.Swap, OrderStatus.Confirmed, OrderStatus.Shipped, "Admin", false, true);
            Assert.True(r2.IsSuccess);

            // Shipped -> Delivered
            var r3 = _stateMachine.ValidateTransition(OrderType.Swap, OrderStatus.Shipped, OrderStatus.Delivered, "Admin", false, true);
            Assert.True(r3.IsSuccess);

            // Delivered -> Completed
            var r4 = _stateMachine.ValidateTransition(OrderType.Swap, OrderStatus.Delivered, OrderStatus.Completed, "User", false, false);
            Assert.True(r4.IsSuccess);
        }

        [Fact]
        public void Shipped_WithoutCourierInfo_Fails()
        {
            var result = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Confirmed, OrderStatus.Shipped, "Admin", false, false);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
        }

        [Fact]
        public void Shipped_ByNonAdmin_Fails()
        {
            var result = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Confirmed, OrderStatus.Shipped, "Seller", false, true);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.Unauthorized, result.ErrorCode);
        }

        [Fact]
        public void Admin_CancelAfterShipped_RequiresReason()
        {
            // Without reason -> ValidationError
            var fail = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Shipped, OrderStatus.Cancelled, "Admin", false, true);
            Assert.False(fail.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, fail.ErrorCode);

            // With reason -> Success
            var pass = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Shipped, OrderStatus.Cancelled, "Admin", true, true);
            Assert.True(pass.IsSuccess);
        }

        [Fact]
        public void User_CannotCancelAfterShipped()
        {
            var result = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Shipped, OrderStatus.Cancelled, "Buyer", true, true);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, result.ErrorCode);
        }

        [Fact]
        public void InvalidJump_PendingToDelivered_Fails()
        {
            var result = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Pending, OrderStatus.Delivered, "Admin", false, false);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, result.ErrorCode);
        }

        [Fact]
        public void FinalStates_CannotTransitionOut()
        {
            // Completed cannot transition to anything
            Assert.False(_stateMachine.CanTransition(OrderType.Sale, OrderStatus.Completed, OrderStatus.Cancelled));
            Assert.False(_stateMachine.CanTransition(OrderType.Sale, OrderStatus.Completed, OrderStatus.Pending));

            // Cancelled cannot transition to anything
            Assert.False(_stateMachine.CanTransition(OrderType.Sale, OrderStatus.Cancelled, OrderStatus.Confirmed));
            Assert.False(_stateMachine.CanTransition(OrderType.Swap, OrderStatus.Cancelled, OrderStatus.AwaitingConfirmation));
        }

        [Fact]
        public void Admin_CannotMakeInvalidStateJumps()
        {
            // Admin cannot jump from Pending to Completed directly
            var result = _stateMachine.ValidateTransition(OrderType.Sale, OrderStatus.Pending, OrderStatus.Completed, "Admin", true, true);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, result.ErrorCode);
        }

        [Theory]
        [InlineData(OrderType.Sale, OrderStatus.Delivered, OrderStatus.Completed)]
        [InlineData(OrderType.Swap, OrderStatus.Delivered, OrderStatus.Completed)]
        [InlineData(OrderType.Sale, OrderStatus.Pending, OrderStatus.Confirmed)]
        [InlineData(OrderType.Swap, OrderStatus.AwaitingConfirmation, OrderStatus.Confirmed)]
        public void Admin_CannotManuallyCompleteOrConfirmOrders(OrderType type, OrderStatus from, OrderStatus to)
        {
            var validation = _stateMachine.ValidateTransition(type, from, to, "Admin", true, true);
            Assert.False(validation.IsSuccess);
            Assert.Equal(ErrorCode.Unauthorized, validation.ErrorCode);
            Assert.DoesNotContain(to, _stateMachine.GetAllowedNext(type, from, "Admin"));
        }
    }
}
