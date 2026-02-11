using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using System.Reflection.Metadata.Ecma335;

namespace WalletApp.Domain.Strategies
{
    // Strategy for subtracting funds from a wallet.
    public class SubtractFundsStrategy: IBalanceAdjustmentStrategy
    {
        // Name of the strategy.
        public string StrategyName => "SubtractFunds";

        // Adjusts the wallet balance by subtracting the specified amount.
        public void AdjustBalance(Wallet wallet, decimal amount)
        {
            if( amount <= 0)
            {
                // Amount to subtract must be greater than zero.
                throw new ArgumentException("Amount to subtract must be greater than zero.", nameof(amount));
            }

            if (wallet.Balance < amount)
            {
                // Insufficient funds in the wallet.
                throw new InvalidOperationException($"Insufficient funds in the wallet. Current balance: { wallet.Balance } { wallet.Currency }, " + $"Requested amount: { amount } { wallet.Currency }");
            }

            // Subtract the amount from the wallet balance.
            wallet.Balance -= amount;

            // Update the wallet's last updated timestamp.
            wallet.UpdatedAt = DateTime.UtcNow;
        }
    }
}
