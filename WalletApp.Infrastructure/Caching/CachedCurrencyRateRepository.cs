using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using WalletApp.Infrastructure.Data.Repositories;
using WalletApp.Infrastructure.Repositories;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace WalletApp.Infrastructure.Caching
{
    // Cached repository decorator for currency rate data operations.
    public class CachedCurrencyRateRepository : ICurrencyRateRepository
    {
        // Inner repository to delegate actual data operations.
        private readonly ICurrencyRateRepository _innerRepository;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CachedCurrencyRateRepository> _logger;

        // Cache keys
        private const string LatestRatesCacheKey = "latest_currency_rates_";
        private const string AllLatestRatesCacheKey = "all_currency_rate";

        private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(30);

        // Constructor to initialize the cached repository with dependencies.
        public CachedCurrencyRateRepository(
            ICurrencyRateRepository innerRepository,
            IMemoryCache cache,
            ILogger<CachedCurrencyRateRepository> logger)
        {
            _innerRepository = innerRepository;
            _cache = cache;
            _logger = logger;
        }


        // Bulk upserts currency rates and invalidates relevant cache entries.
        public async Task BulkUpsertRatesAsync(List<CurrencyRate> rates, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Bulk upserting {count} currency rates. Invalidating relevant cache entries.", rates.Count);

            // Delegate the bulk upsert operation to the inner repository.
            await _innerRepository.BulkUpsertRatesAsync(rates, cancellationToken);

            // Invalidate cache entries for the affected currencies.
            foreach (var rate in rates)
            {
                var cacheKey = $"{LatestRatesCacheKey}{rate.Currency}";
                _cache.Remove(cacheKey);
            }

            // Invalidate the cache entry for all latest rates.
            _cache.Remove(AllLatestRatesCacheKey);

            _logger.LogDebug("Chache cleared!");
        }

        // Retrieves all latest currency rates, utilizing caching for performance.
        public async Task<Dictionary<string, decimal>> GetAllLatestRatesAsync(CancellationToken cancellationToken)
        {
            // Check if the data is already cached.
            if (_cache.TryGetValue<Dictionary<string, decimal>>(AllLatestRatesCacheKey, out var cachedRates))
            {
                _logger.LogDebug("Cache hit for all latest currency rates ({count} currencies).", cachedRates.Count);
                return cachedRates;
            }

            // Cache miss - fetch from the inner repository.
            _logger.LogDebug("Cache miss for all latest currency rates. Fetching from database.");
            var rates = await _innerRepository.GetAllLatestRatesAsync(cancellationToken);

            // Store the fetched data in the cache.
            _cache.Set(
                    AllLatestRatesCacheKey,
                    rates,
                    new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = _cacheDuration,
                        Size = 1
                    });


            _logger.LogInformation("Cached all latest currency rates ({count} currencies)", rates.Count);

            return rates;
        }

        // Retrieves the latest rate for a specific currency, utilizing caching for performance.
        public async Task<CurrencyRate?> GetLatestRateAsync(string currency, CancellationToken cancellationToken)
        {
            // Check if the data is already cached.
            var cacheKey = $"{LatestRatesCacheKey}{currency}";

            if(_cache.TryGetValue<CurrencyRate>(cacheKey, out var cachedRate))
            {
                _logger.LogDebug("Cache hit for latest rate of currency: {Currency}", currency);
                return cachedRate;
            }

            _logger.LogDebug("Cache miss for latest rate of currency: {Currency}. Fetching from database.", currency);
            var rate = await _innerRepository.GetLatestRateAsync(currency, cancellationToken);

            if(rate != null)
            {
                _cache.Set(
                        cacheKey,
                        rate,
                        new MemoryCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = _cacheDuration,
                            Size = 1
                        });

                _logger.LogDebug("Cached latest rate for currency: {Currency} with duration: {Duration}", currency, _cacheDuration);
            }

            return rate;
        }

        // Retrieves the rate for a specific currency on a given date.
        public async Task<CurrencyRate?> GetRateForDateAsync(string currency, DateTime date, CancellationToken cancellationToken)
        {
            return await _innerRepository.GetRateForDateAsync(currency, date, cancellationToken);
        }
    }

    // Extension methods for registering the cached currency rate repository.
    public static class CacheCurrencyRatesRepositoryExtensions
    {
        // Registers the CachedCurrencyRateRepository in the service collection.
        public static IServiceCollection AddCachedCurrencyRateRepository(this IServiceCollection services)
        {
            // Register the inner CurrencyRateRepository.
            services.AddScoped<CurrencyRateRepository>();

            // Register the CachedCurrencyRateRepository as the implementation of ICurrencyRateRepository.
            services.AddScoped<ICurrencyRateRepository>(provider =>
            {
                var innerRepository = provider.GetRequiredService<CurrencyRateRepository>();
                var cache = provider.GetRequiredService<IMemoryCache>();
                var logger = provider.GetRequiredService<ILogger<CachedCurrencyRateRepository>>();
                return new CachedCurrencyRateRepository(innerRepository, cache, logger);
            });

            return services;
        }

    }
}
