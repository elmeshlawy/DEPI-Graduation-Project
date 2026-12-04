using SwapIt.BLL.Rules;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class FeeCalculatorTests
    {
        private readonly FeeCalculator _calculator = new();
        private readonly FeeSettings _settings = new()
        {
            SwapFeePerParty = 50.00m,
            SaleCommissionPercent = 5.00m,
            ShippingFee = 30.00m
        };

        [Fact]
        public void CalculateSaleBuyer_ComputesItemPricePlusShipping()
        {
            var result = _calculator.CalculateSaleBuyer(200.00m, _settings);

            Assert.Equal(200.00m, result.ItemPrice);
            Assert.Equal(30.00m, result.ShippingFee);
            Assert.Equal(230.00m, result.TotalAmount);
        }

        [Fact]
        public void CalculateSaleDetails_ComputesCommissionAndSellerEarnings()
        {
            var result = _calculator.CalculateSaleDetails(200.00m, _settings);

            Assert.Equal(200.00m, result.ItemPrice);
            Assert.Equal(5.00m, result.CommissionPercent);
            Assert.Equal(10.00m, result.CommissionAmount); // 5% of 200
            Assert.Equal(30.00m, result.ShippingFee);
            Assert.Equal(230.00m, result.TotalAmount);
            Assert.Equal(190.00m, result.SellerEarnings); // 200 - 10
        }

        [Fact]
        public void CalculateSwap_IncludesShippingInFee_ShippingFeeIsZero()
        {
            var result = _calculator.CalculateSwap(cashTopUp: 0m, _settings);

            Assert.Equal(50.00m, result.SwapFeePerParty);
            Assert.Equal(0m, result.ShippingFee);
            Assert.Equal(50.00m, result.Proposer.AmountToPay);
            Assert.Equal(0m, result.Proposer.AmountToReceive);
            Assert.Equal(50.00m, result.Owner.AmountToPay);
            Assert.Equal(0m, result.Owner.AmountToReceive);
        }

        [Fact]
        public void CalculateSwap_WithPositiveTopUp_AddsToProposerAndPaysToOwner()
        {
            var result = _calculator.CalculateSwap(cashTopUp: 75.00m, _settings);

            Assert.Equal(75.00m, result.CashTopUp);
            Assert.Equal(125.00m, result.Proposer.AmountToPay); // 50 fee + 75 top-up
            Assert.Equal(0m, result.Proposer.AmountToReceive);
            Assert.Equal(50.00m, result.Owner.AmountToPay); // 50 fee
            Assert.Equal(75.00m, result.Owner.AmountToReceive); // 75 top-up
        }

        [Fact]
        public void CalculateSwap_OwnerPays_AddsToOwnerAndPaysToProposer_KeepsSwapFeeSeparate()
        {
            var result = _calculator.CalculateSwap(cashTopUp: 500.00m, PriceDifferenceDirection.OwnerPays, _settings);

            Assert.Equal(500.00m, result.CashTopUp);
            Assert.Equal(50.00m, result.Owner.PlatformFee);
            Assert.Equal(550.00m, result.Owner.AmountToPay); // 50 fee + 500 difference
            Assert.Equal(0m, result.Owner.AmountToReceive);
            Assert.Equal(50.00m, result.Proposer.PlatformFee);
            Assert.Equal(50.00m, result.Proposer.AmountToPay); // 50 fee only
            Assert.Equal(500.00m, result.Proposer.AmountToReceive); // 500 difference
        }

        [Fact]
        public void CalculateSwap_NegativeTopUp_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _calculator.CalculateSwap(-10m, _settings));
        }

        [Theory]
        [InlineData(99.999, 100.00)]
        [InlineData(10.554, 10.55)]
        [InlineData(10.555, 10.56)]
        public void Rounding_MidpointAwayFromZero(decimal input, decimal expected)
        {
            var result = _calculator.CalculateSaleBuyer(input, new FeeSettings { ShippingFee = 0m });
            Assert.Equal(expected, result.ItemPrice);
        }
    }
}
