using Microsoft.Extensions.Logging;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using WalletApp.Gateway.Interfaces;
using Quartz;


namespace WalletApp.Infrastructure.Jobs
{
    // Job responsible for updating currency rates from the European Central Bank (ECB).
    public class CurrencyRateUpdateJob : IJob
    {
        // Dependencies injected via constructor
        private readonly IEcbGateway _ecbGateway;
        private readonly ICurrencyRateRepository _currencyRateRepository;
        private readonly ILogger _logger;

        public CurrencyRateUpdateJob(
            IEcbGateway ecbGateway,
            ICurrencyRateRepository currencyRateRepository,
            ILogger<CurrencyRateUpdateJob> logger)
        {
            _ecbGateway = ecbGateway;
            _currencyRateRepository = currencyRateRepository;
            _logger = logger;
        }


        // Main execution method for the job
        public async Task Execute(IJobExecutionContext context)
        {
            // Log job start
            var jobKey = context.JobDetail.Key;
            _logger.LogInformation("CurrencyRateUpdateJob started at {StartTime} for job {JobKey}", DateTimeOffset.Now, jobKey);

            // Fetch latest currency rates from ECB
            try
            {
                _logger.LogDebug("Fetching latest currency rates from ECB...");

                // Call to external gateway to get rates
                var ecbResponse = await _ecbGateway.GetLatestRatesAsync(context.CancellationToken);

                // Validate response
                if (ecbResponse?.Rates == null || !ecbResponse.Rates.Any())
                {
                    _logger.LogWarning("No currency rates received from ECB. Skipping Update.");
                    return;
                }

                _logger.LogInformation("Fetched {Count} rates from ECB for date {Date}", ecbResponse.Rates.Count, ecbResponse.ReferenceDate);

                // Map response to domain entities
                var currencyRates = ecbResponse.Rates
                    .Select(rate => new CurrencyRate
                    {
                        Currency = rate.Currency,
                        Rate = rate.Rate,
                        Date = rate.Date,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    }).ToList();

                _logger.LogDebug("Upserting {Count} rates into database ...", currencyRates.Count);

                // Upsert rates into the repository
                await _currencyRateRepository.BulkUpsertRatesAsync(currencyRates, context.CancellationToken);

                _logger.LogInformation("Successfully upserted currency rates. Job {JobKey} completed at {EndTime}", jobKey, DateTime.UtcNow);
            }

            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while executing CurrencyRateUpdateJob for job {JobKey}", jobKey);
            }
        }
    }

    // Configuration class for setting up the CurrencyRateUpdateJob with Quartz.NET
    public static class CurrencyRateUpdateJobConfiguration
    {
        // Configures the Quartz job and its trigger
        public static void ConfigureQuartz(this IServiceCollectionQuartzConfigurator quartz)
        {
            // Define job key
            var jobKey = new JobKey("CurrencyRateUpdateJob", "CurrencyJobs");

            // Register the job with Quartz
            quartz.AddJob<CurrencyRateUpdateJob> (opts => opts
                .WithIdentity(jobKey)
                .WithDescription("Ferches and uodates currency rates from ECB")
                );

            // Define a trigger that runs every minute
            quartz.AddTrigger(opts => opts
            .ForJob(jobKey)
            .WithIdentity("CurrencyRateUpdateTrigger", "CurrencyJobs")
            .WithDescription("Runs every minute to update currency rates")
            .WithCronSchedule("0 * * ? * *")
            .StartNow()
            );

        }
        
    }
}
