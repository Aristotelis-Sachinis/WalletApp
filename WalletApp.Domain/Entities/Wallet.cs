

namespace WalletApp.Domain.Entities
{
    // Represents a digital wallet with balance and currency information.
    public class Wallet
    {
        // Unique identifier for the wallet.
        public long Id { get; set; }

        // The balance amount in the wallet.
        public decimal Balance { get; set; }

        // The currency code of the wallet (e.g., USD, EUR).
        public string Currency { get; set; } = string.Empty;

        // Timestamp for when the wallet was created.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Timestamp for when the wallet was last updated.
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

}
