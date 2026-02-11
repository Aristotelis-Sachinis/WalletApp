using Microsoft.Extensions.Logging;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using WalletApp.Domain.Strategies;

namespace WalletApp.Infrastructure.Services
{
    // Service implementation for managing wallet operations.
    public interface IWalletService
    {
        Task<Wallet> CreateWalletAsync(string currency, decimal initialBalance = 0, CancellationToken cancellationToken=default);
        Task<WalletBalanceResponse> GetWalletBalanceAsync(long walletId, string? targetCurrency = null, CancellationToken cancellationToken=default);
        Task AdjustWalletBalanceAsync(long walletId, decimal amount, string currency, string strategy, CancellationToken cancellationToken = default);
    }

    // Response model for wallet balance information.
    public class WalletBalanceResponse
    {
        public long WalletId { get; set; }
        public decimal OriginalBalance { get; set; }
        public string OriginalCurrency { get; set; } = string.Empty;
        public decimal? ConvertedBalance { get; set; }
        public string? ConvertedCurrency { get; set; }
        public DateTime AsOfDate { get; set; }
    }

    // Implementation of the wallet service.
    public class WalletService : IWalletService
    {
        private readonly IWalletRepository _walletRepository;
        private readonly ICurrencyRateRepository _currencyRateRepository;
        private readonly BalanceAdjustmentStrategyFactory _strategy;
        private readonly ILogger<WalletService> _logger;

        public WalletService(
            IWalletRepository walletRepository,
            ICurrencyRateRepository currencyRateRepository,
            BalanceAdjustmentStrategyFactory strategy,
            ILogger<WalletService> logger)
        {
            _walletRepository = walletRepository;
            _currencyRateRepository = currencyRateRepository;
            _strategy = strategy;
            _logger = logger;
        }

        // Adjusts the wallet balance based on the specified strategy.
        public async Task AdjustWalletBalanceAsync(long walletId, decimal amount, string currency, string strategy, CancellationToken cancellationToken)
        {
            if (amount <= 0)
            {
                throw new ArgumentException("Amount must be positive", nameof(amount));
            }

            // Retrieve the wallet by ID.
            var wallet = await _walletRepository.GetByIdAsync(walletId, cancellationToken);
            if (wallet == null)
            {
                throw new KeyNotFoundException($"Wallet with ID {walletId} not found");
            }

            // Convert the amount to the wallet's currency if necessary.
            decimal amountInWalletCurrency;
            if (string.Equals(currency, wallet.Currency, StringComparison.OrdinalIgnoreCase))
            {
                amountInWalletCurrency = amount;
            }
            else
            {
                amountInWalletCurrency = await ConvertCurrencyAsync(
                    amount,
                    currency,
                    wallet.Currency,
                    cancellationToken);

                _logger.LogDebug("Converted adjustment amount from {Amount} {FromCurrency} to {ConvertedAmount} {ToCurrency}",
                    amount, currency, amountInWalletCurrency, wallet.Currency);
            }

            // Apply the balance adjustment strategy.
            var adjustmentStrategy = _strategy.CreateStrategy(strategy);

            var originalBalance = wallet.Balance;

            adjustmentStrategy.AdjustBalance(wallet, amountInWalletCurrency);

            await _walletRepository.UpdateAsync(wallet, cancellationToken);

            _logger.LogInformation(
                "Adjusted wallet {WalletId} balance using {Strategy}: {OriginalBalance} -> {NewBalance} {Currency}",
                walletId, adjustmentStrategy.StrategyName, originalBalance, wallet.Balance, wallet.Currency);
        }

        // Creates a new wallet with the specified currency and initial balance.
        public async Task<Wallet> CreateWalletAsync(string currency, decimal initialBalance, CancellationToken cancellationToken)
        {
            // Validate currency by checking if a rate exists.
            var currencyRate = await _currencyRateRepository.GetLatestRateAsync(currency, cancellationToken);

            if (currencyRate == null)
            {
                throw new ArgumentException($"Currency rate for {currency} not found.");
            }

            // Create and persist the new wallet.
            var wallet = new Wallet
            {
                Currency = currency.ToUpperInvariant(),
                Balance = initialBalance,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Save the wallet to the repository.
            var createdWallet = await _walletRepository.CreateAsync(wallet, cancellationToken);

            _logger.LogInformation("Created wallet with ID {WalletId}, Currency: {Currency}, Initial Balance: {InitialBalance}", createdWallet.Id, createdWallet.Currency, createdWallet.Balance);

            return createdWallet;
        }

        // Retrieves the wallet balance, optionally converting it to a target currency.
        public async Task<WalletBalanceResponse> GetWalletBalanceAsync(long walletId, string? targetCurrency, CancellationToken cancellationToken)
        {
            var wallet = await _walletRepository.GetByIdAsync(walletId, cancellationToken);

            if (wallet == null)
            {
                throw new KeyNotFoundException($"Wallet with ID {walletId} not found.");
            }

            var response = new WalletBalanceResponse
            {
                WalletId = wallet.Id,
                OriginalBalance = wallet.Balance,
                OriginalCurrency = wallet.Currency,
                AsOfDate = DateTime.UtcNow
            };

            // Perform currency conversion if a target currency is specified and differs from the wallet's currency.
            if (!string.IsNullOrEmpty(targetCurrency) &&
            !string.Equals(targetCurrency, wallet.Currency, StringComparison.OrdinalIgnoreCase))
            {
                var convertedAmount = await ConvertCurrencyAsync(
                    wallet.Balance,
                    wallet.Currency,
                    targetCurrency,
                    cancellationToken);

                response.ConvertedBalance = convertedAmount;
                response.ConvertedCurrency = targetCurrency.ToUpperInvariant();

                _logger.LogDebug("Converted wallet {WalletId} balance from {FromAmount} {FromCurrency} to {ToAmount} {ToCurrency}",
                    walletId, wallet.Balance, wallet.Currency, convertedAmount, targetCurrency);
            }

            return response;
        }

        // Converts an amount from one currency to another using the latest exchange rates.
        private async Task<decimal> ConvertCurrencyAsync(
        decimal amount,
        string fromCurrency,
        string toCurrency,
        CancellationToken cancellationToken)
        {
            // If the currencies are the same, return the original amount.
            if (string.Equals(fromCurrency, toCurrency, StringComparison.OrdinalIgnoreCase))
            {
                return amount;
            }

            // Retrieve the latest exchange rates for both currencies.
            var fromRate = await _currencyRateRepository.GetLatestRateAsync(fromCurrency.ToUpperInvariant(), cancellationToken);
            var toRate = await _currencyRateRepository.GetLatestRateAsync(toCurrency.ToUpperInvariant(), cancellationToken);

            if (fromRate == null)
            {
                throw new InvalidOperationException($"Exchange rate not found for currency: {fromCurrency}");
            }

            if (toRate == null)
            {
                throw new InvalidOperationException($"Exchange rate not found for currency: {toCurrency}");
            }

            // Perform the currency conversion.
            var convertedAmount = amount * (toRate.Rate / fromRate.Rate);

            return Math.Round(convertedAmount, 2);
        }
    }
}
