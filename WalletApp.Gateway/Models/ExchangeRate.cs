namespace WalletApp.Gateway.Models
{
    // Represents an single exchange rate from EUR to a specific currency.
    public class ExchangeRate
    {
        // The three-letter currency code (e.g., USD, GBP).
        public string Currency { get; set; } = string.Empty;

        // The exchange rate value.
        public decimal Rate { get; set; }

        // The date for which the exchange rate is applicable.
        public DateTime Date { get; set; }
    }
}
