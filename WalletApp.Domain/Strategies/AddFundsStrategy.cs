using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;

namespace WalletApp.Domain.Strategies
{
    // Strategy for adding funds to a wallet.
    public class AddFundsStrategy : IBalanceAdjustmentStrategy
    {
        // Name of the strategy.
        public string StrategyName => "AddFunds";

        // Adjusts the wallet balance by adding the specified amount.
        public void AdjustBalance(Wallet wallet, decimal amount)
        {
            if (amount <= 0)
            {
                // Ensure the amount to add is positive.
                throw new ArgumentException("Amount to add must be greater than zero.", nameof(amount));
            }

            // Add the amount to the wallet balance.
            wallet.Balance += amount;

            // Update the wallet's last updated timestamp.
            wallet.UpdatedAt = DateTime.UtcNow;
        }
    }
}
