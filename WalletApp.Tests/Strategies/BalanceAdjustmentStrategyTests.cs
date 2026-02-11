using FluentAssertions;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Strategies;


namespace WalletApp.Tests.Strategies
{
    // Unit tests for balance adjustment strategies.
    // Covers AddFundsStrategy, SubtractFundsStrategy, ForceSubtractFundsStrategy, and BalanceAdjustmentStrategyFactory.
    // Tests include valid and invalid scenarios for each strategy.
    public class BalanceAdjustmentStrategyTests
    {
        [Fact]
        public void AddFundsStrategy_ShouldIncreaseBalance_WhenValidAmountProvided()
        {
            var strategy = new AddFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 100m,
                Currency = "USD"
            };
            var amountToAdd = 50m;

            strategy.AdjustBalance(wallet, amountToAdd);

            wallet.Balance.Should().Be(150m);
        }

        [Fact]
        public void AddFundsStrategy_ShouldUpdateTimestamp_WhenBalanceAdjusted()
        {
            var strategy = new AddFundsStrategy();
            var originalTime = new DateTime(2024, 1, 1);
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 100m,
                Currency = "USD",
                UpdatedAt = originalTime
            };

            strategy.AdjustBalance(wallet, 50m);

            wallet.UpdatedAt.Should().BeAfter(originalTime);
        }

        [Theory] 
        [InlineData(0)]
        [InlineData(-50)]
        [InlineData(-0.01)]
        public void AddFundsStrategy_ShouldThrowArgumentException_WhenAmountIsNotPositive(decimal invalidAmount)
        {
            var strategy = new AddFundsStrategy();
            var wallet = new Wallet { Id = 1, Balance = 100m, Currency = "USD" };

            var act = () => strategy.AdjustBalance(wallet, invalidAmount);
            act.Should().Throw<ArgumentException>()
               .WithMessage("*greater than zero*");
        }


        [Fact]
        public void SubtractFundsStrategy_ShouldDecreaseBalance_WhenSufficientFundsAvailable()
        {
            var strategy = new SubtractFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 100m,
                Currency = "USD"
            };

            strategy.AdjustBalance(wallet, 30m);

            wallet.Balance.Should().Be(70m);
        }

        [Fact]
        public void SubtractFundsStrategy_ShouldAllowSubtractingExactBalance()
        {
            var strategy = new SubtractFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 100m,
                Currency = "USD"
            };

            strategy.AdjustBalance(wallet, 100m);

            wallet.Balance.Should().Be(0m);
        }

        [Fact]
        public void SubtractFundsStrategy_ShouldThrowInvalidOperationException_WhenInsufficientFunds()
        {
            var strategy = new SubtractFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 50m,
                Currency = "USD"
            };

            var act = () => strategy.AdjustBalance(wallet, 100m);
            act.Should().Throw<InvalidOperationException>()
               .WithMessage("*Insufficient funds*");

            wallet.Balance.Should().Be(50m);
        }


        [Fact]
        public void ForceSubtractFundsStrategy_ShouldAllowNegativeBalance()
        {
            var strategy = new ForceSubtractFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = 50m,
                Currency = "USD"
            };

            strategy.AdjustBalance(wallet, 100m);

            wallet.Balance.Should().Be(-50m);
        }

        [Fact]
        public void ForceSubtractFundsStrategy_ShouldWork_WhenBalanceAlreadyNegative()
        {
            var strategy = new ForceSubtractFundsStrategy();
            var wallet = new Wallet
            {
                Id = 1,
                Balance = -20m,
                Currency = "USD"
            };

            strategy.AdjustBalance(wallet, 30m);

            wallet.Balance.Should().Be(-50m);
        }


        [Theory]
        [InlineData("AddFunds", typeof(AddFundsStrategy))]
        [InlineData("addfunds", typeof(AddFundsStrategy))]
        [InlineData("SubtractFunds", typeof(SubtractFundsStrategy))]
        [InlineData("ForceSubtractFunds", typeof(ForceSubtractFundsStrategy))]
        public void StrategyFactory_ShouldCreateCorrectStrategy_ForValidStrategyName(
            string strategyName, Type expectedType)
        {
            var factory = new BalanceAdjustmentStrategyFactory();

            var strategy = factory.CreateStrategy(strategyName);

            strategy.Should().BeOfType(expectedType);
        }

        [Fact]
        public void StrategyFactory_ShouldThrowArgumentException_ForInvalidStrategyName()
        {
            var factory = new BalanceAdjustmentStrategyFactory();

            var act = () => factory.CreateStrategy("InvalidStrategy");
            act.Should().Throw<ArgumentException>()
               .WithMessage("*Unknown strategy*");
        }

    }
}
