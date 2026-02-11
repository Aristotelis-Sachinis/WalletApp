using Microsoft.EntityFrameworkCore;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using WalletApp.Infrastructure.Data;

namespace WalletApp.Infrastructure.Repositories;

// Repository implementation for managing currency rate data operations.
public class CurrencyRateRepository : ICurrencyRateRepository
{
    private readonly ApplicationDbContext _context;

    public CurrencyRateRepository(ApplicationDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // Retrieves the latest currency rate for a specified currency.
    public async Task<CurrencyRate?> GetLatestRateAsync(string currency, CancellationToken cancellationToken = default)
    {
        // Query explanation:
        // 1. Filter by currency
        // 2. Order by date descending (newest first)
        // 3. Take the first result
        // This uses our IX_CurrencyRates_Currency_Date_Desc index for optimal performance
        return await _context.CurrencyRates
            .Where(cr => cr.Currency == currency)
            .OrderByDescending(cr => cr.Date)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Retrieves the currency rate for a specified currency on a given date.
    public async Task<CurrencyRate?> GetRateForDateAsync(string currency, DateTime date, CancellationToken cancellationToken = default)
    {
        // Extract just the date part to match our database schema
        var dateOnly = date.Date;

        // Query explanation:
        // 1. Filter by currency and exact date
        // 2. Take the first result (there should be at most one per currency-date)
        // This uses our PK_CurrencyRates_Currency_Date primary key index for optimal performance
        return await _context.CurrencyRates
            .Where(cr => cr.Currency == currency && cr.Date == dateOnly)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Retrieves all latest currency rates as a dictionary.
    public async Task<Dictionary<string, decimal>> GetAllLatestRatesAsync(CancellationToken cancellationToken = default)
    {
        // This query is more complex because we need the latest rate for EACH currency
        // We use a GROUP BY approach:
        // 1. Group all rates by currency
        // 2. For each group, find the maximum (latest) date
        // 3. Get the rate for that currency-date combination

        var latestRates = await _context.CurrencyRates
            .GroupBy(cr => cr.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                LatestDate = g.Max(cr => cr.Date)
            })
            .Join(_context.CurrencyRates,
                x => new { x.Currency, Date = x.LatestDate },
                cr => new { cr.Currency, cr.Date },
                (x, cr) => new { cr.Currency, cr.Rate })
            .ToDictionaryAsync(x => x.Currency, x => x.Rate, cancellationToken);

        return latestRates;
    }

    // Performs a bulk upsert (insert or update) of multiple currency rates.
    public async Task BulkUpsertRatesAsync(List<CurrencyRate> rates, CancellationToken cancellationToken = default)
    {
        // If there are no rates to process, exit early
        if (rates == null || !rates.Any())
            return;

        // Step 1: Create a temp table to hold our new data
        // We use a table variable which is faster than a temp table for small datasets
        var sql = @"
            DECLARE @SourceData TABLE (
                Currency NVARCHAR(3),
                Rate DECIMAL(18, 6),
                [Date] DATE,
                CreatedAt DATETIME2,
                UpdatedAt DATETIME2
            );

            INSERT INTO @SourceData (Currency, Rate, [Date], CreatedAt, UpdatedAt)
            VALUES ";

        // Step 2: Build the VALUES clause with all our rates
        // We use parameterized queries to prevent SQL injection
        var parameters = new List<Microsoft.Data.SqlClient.SqlParameter>();
        var valuesClauses = new List<string>();

        for (int i = 0; i < rates.Count; i++)
        {
            var rate = rates[i];
            var currencyParam = $"@Currency{i}";
            var rateParam = $"@Rate{i}";
            var dateParam = $"@Date{i}";
            var nowParam = $"@Now{i}";

            valuesClauses.Add($"({currencyParam}, {rateParam}, {dateParam}, {nowParam}, {nowParam})");

            parameters.Add(new Microsoft.Data.SqlClient.SqlParameter(currencyParam, rate.Currency));
            parameters.Add(new Microsoft.Data.SqlClient.SqlParameter(rateParam, rate.Rate));
            parameters.Add(new Microsoft.Data.SqlClient.SqlParameter(dateParam, rate.Date.Date));
            parameters.Add(new Microsoft.Data.SqlClient.SqlParameter(nowParam, DateTime.UtcNow));
        }

        sql += string.Join(",\n            ", valuesClauses) + ";\n\n";

        // Step 3: Execute the MERGE statement
        // It matches source data (our temp table) with target data (CurrencyRates table)
        sql += @"
            MERGE INTO CurrencyRates AS target
            USING @SourceData AS source
            ON target.Currency = source.Currency AND target.[Date] = source.[Date]
            
            WHEN MATCHED THEN
                UPDATE SET
                    target.Rate = source.Rate,
                    target.UpdatedAt = source.UpdatedAt
            
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (Currency, Rate, [Date], CreatedAt, UpdatedAt)
                VALUES (source.Currency, source.Rate, source.[Date], source.CreatedAt, source.UpdatedAt);
        ";

        // Execute the SQL
        await _context.Database.ExecuteSqlRawAsync(sql, parameters, cancellationToken);
    }
}