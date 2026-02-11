
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;

namespace WalletApp.Domain.Strategies
{
    // Strategy for forcefully subtracting funds from a wallet, allowing negative balances.
    public class ForceSubtractFundsStrategy: IBalanceAdjustmentStrategy
    {
        // Name of the strategy.
        public string StrategyName => "ForceSubtractFunds";

        // Adjusts the wallet balance by subtracting the specified amount, allowing negative balances.
        public void AdjustBalance(Wallet wallet, decimal amount)
        {
            if (amount <= 0)
            {
                // Ensure the amount to subtract is positive.
                throw new ArgumentException("Amount to subtract must be greater than zero.", nameof(amount));
            }

            // Subtract the amount from the wallet balance.
            wallet.Balance -= amount;

            // Update the wallet's last updated timestamp.
            wallet.UpdatedAt = DateTime.UtcNow;
        }
    }
}
