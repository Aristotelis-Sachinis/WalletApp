using WalletApp.Domain.Entities;

namespace WalletApp.Domain.Interfaces
{
    // Interface for balance adjustment strategies, using Strategy Design Pattern.
    public interface IBalanceAdjustmentStrategy
    {
        // Adjusts the balance of the given wallet by the specified amount according to the strategy.
        void AdjustBalance(Wallet wallet, decimal amount);

        // Name of the strategy for identification purposes.
        string StrategyName { get; }

    }
}
