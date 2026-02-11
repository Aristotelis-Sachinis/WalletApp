

namespace WalletApp.Domain.Entities
{
    // Represents a currency exchange rate for a specific date.
    public class CurrencyRate
    {
        // Unique identifier for the currency rate entry.
        public long Id { get; set; }

        // The three-letter currency code (e.g., USD, EUR).
        public string Currency { get; set; } = string.Empty;

        // The exchange rate from EUR to the specified currency.
        public decimal Rate { get; set; }

        // The date for which the exchange rate is applicable.
        public DateTime Date { get; set; }

        // Timestamp for when the entry was created.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


        // Timestamp for when the entry was last updated.
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
