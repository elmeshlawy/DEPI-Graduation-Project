using SwapIt.BLL.Common;
using SwapIt.BLL.Rules;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.Tests.Fakes;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class AdminAndValidationTests
    {
        [Fact]
        public async Task AdminGuard_RejectsNonAdmin()
        {
            var bridge = new FakeIdentityBridge();
            var normalUserId = Guid.NewGuid();
            bridge.SetAdmin(normalUserId, false);

            var result = await AdminGuard.EnsureAdminAsync(bridge, normalUserId);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.Unauthorized, result.ErrorCode);
        }

        [Fact]
        public async Task AdminGuard_AllowsAdmin()
        {
            var bridge = new FakeIdentityBridge();
            var adminId = Guid.NewGuid();
            bridge.SetAdmin(adminId, true);

            var result = await AdminGuard.EnsureAdminAsync(bridge, adminId);
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(-5, 5, 30)] // Negative swap fee
        [InlineData(15000, 5, 30)] // Exceeds MaxFee
        [InlineData(50, -1, 30)] // Negative commission %
        [InlineData(50, 105, 30)] // Commission > 100%
        [InlineData(50, 5, -10)] // Negative shipping fee
        public void FeeSettingsValidator_RejectsOutOfRangeValues(decimal swapFee, decimal commission, decimal shipping)
        {
            var result = FeeSettingsValidator.Validate(swapFee, commission, shipping);
            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
        }

        [Fact]
        public void FeeSettingsValidator_AcceptsValidValues()
        {
            var result = FeeSettingsValidator.Validate(50.00m, 5.00m, 30.00m);
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void PaymentStatusRules_UnpaidToPaid_Succeeds()
        {
            var result = PaymentStatusRules.ValidateTransition(PaymentStatus.Unpaid, PaymentStatus.Paid, OrderStatus.Confirmed);
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void PaymentStatusRules_PaidToRefunded_RequiresCancelledOrder()
        {
            // If order is not cancelled -> fails
            var fail = PaymentStatusRules.ValidateTransition(PaymentStatus.Paid, PaymentStatus.Refunded, OrderStatus.Shipped);
            Assert.False(fail.IsSuccess);

            // If order is cancelled -> succeeds
            var pass = PaymentStatusRules.ValidateTransition(PaymentStatus.Paid, PaymentStatus.Refunded, OrderStatus.Cancelled);
            Assert.True(pass.IsSuccess);
        }

        [Fact]
        public void PaymentStatusRules_InvalidTransition_Fails()
        {
            var result = PaymentStatusRules.ValidateTransition(PaymentStatus.Refunded, PaymentStatus.Paid, OrderStatus.Cancelled);
            Assert.False(result.IsSuccess);
        }

        [Fact]
        public void CsvWriter_NeutralizesFormulaInjectionCharacters()
        {
            var triggers = new[] { "=SUM(A1:A10)", "+cmd|' /C calc'!A0", "-2+3*[1]", "@IMPORTXML()", "\tTAB_INJECT", "\rCR_INJECT" };

            foreach (var input in triggers)
            {
                var escaped = CsvWriter.EscapeCell(input);
                Assert.StartsWith("'", escaped.TrimStart('"'));
            }
        }

        [Fact]
        public void CsvWriter_EscapesCommasAndQuotes()
        {
            var cellWithComma = CsvWriter.EscapeCell("Cairo, Egypt");
            Assert.Equal("\"Cairo, Egypt\"", cellWithComma);

            var cellWithQuote = CsvWriter.EscapeCell("14\" Laptop");
            Assert.Equal("\"14\"\" Laptop\"", cellWithQuote);
        }

        [Fact]
        public void CsvWriter_IncludesUtf8Bom()
        {
            var headers = new[] { "Col1" };
            var rows = new[] { new[] { "Val1" } };
            var bytes = CsvWriter.WriteCsv(headers, rows);

            // UTF-8 BOM is 0xEF, 0xBB, 0xBF
            Assert.True(bytes.Length >= 3);
            Assert.Equal(0xEF, bytes[0]);
            Assert.Equal(0xBB, bytes[1]);
            Assert.Equal(0xBF, bytes[2]);
        }

        [Fact]
        public void RevenueCalculator_OnlyCompletedOrdersCount()
        {
            var order = new Order
            {
                Type = OrderType.Sale,
                Status = OrderStatus.Delivered, // Not completed
                CommissionAmount = 50m
            };

            var rev = RevenueCalculator.CalculatePlatformRevenue(order);
            Assert.Equal(0m, rev);

            order.Status = OrderStatus.Completed;
            var completedRev = RevenueCalculator.CalculatePlatformRevenue(order);
            Assert.Equal(50m, completedRev);
        }

        [Fact]
        public void RevenueCalculator_SwapExcludesCashTopUp()
        {
            var swapOrder = new Order
            {
                Type = OrderType.Swap,
                Status = OrderStatus.Completed,
                OrderParties = new List<OrderParty>
                {
                    new OrderParty { Role = PartyRole.Proposer, PlatformFee = 50m, AmountToPay = 150m }, // 50 fee + 100 topup
                    new OrderParty { Role = PartyRole.Owner, PlatformFee = 50m, AmountToReceive = 100m }
                }
            };

            var rev = RevenueCalculator.CalculatePlatformRevenue(swapOrder);
            Assert.Equal(100m, rev); // 50 + 50 platform fee only; 100 top-up is excluded!
        }
    }
}
