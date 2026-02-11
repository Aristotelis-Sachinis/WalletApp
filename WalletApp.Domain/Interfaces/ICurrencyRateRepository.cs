using WalletApp.Domain.Entities;

namespace WalletApp.Domain.Interfaces;

// Repository interface for managing currency rates data operations.
public interface ICurrencyRateRepository
{
    // Retrieves the latest currency rate for the specified currency.
    Task<CurrencyRate?> GetLatestRateAsync(string currency, CancellationToken cancellationToken = default);

    // Retrieves the currency rate for the specified currency on a given date.
    Task<CurrencyRate?> GetRateForDateAsync(string currency, DateTime date, CancellationToken cancellationToken = default);

    // Retrieves all latest currency rates as a dictionary with currency codes as keys and rates as values.
    Task<Dictionary<string, decimal>> GetAllLatestRatesAsync(CancellationToken cancellationToken = default);

    // Performs a bulk upsert (insert or update) of multiple currency rates.
    Task BulkUpsertRatesAsync(List<CurrencyRate> rates, CancellationToken cancellationToken = default);

}
