

using WalletApp.Domain.Interfaces;

namespace WalletApp.Domain.Strategies
{
    // Factory class to create instances of balance adjustment strategies based on a strategy name.
    public class BalanceAdjustmentStrategyFactory
    {
        // Creates an instance of a balance adjustment strategy based on the provided strategy name.
        public IBalanceAdjustmentStrategy CreateStrategy(string strategyName)
        {
            // Use pattern matching to return the appropriate strategy instance.
            return strategyName?.ToLowerInvariant() switch
            {
                "addfunds" => new AddFundsStrategy(),
                "subtractfunds" => new SubtractFundsStrategy(),
                "forcesubtractfunds" => new ForceSubtractFundsStrategy(),
                _ => throw new ArgumentException($"Unknown strategy: {strategyName}. " + "Valid strategies are: AddFunds, SubtractFunds and ForceSubtractFunds. ", nameof(strategyName))
            };
        }

    }
}
