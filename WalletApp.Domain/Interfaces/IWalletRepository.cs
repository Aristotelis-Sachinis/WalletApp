using WalletApp.Domain.Entities;


namespace WalletApp.Domain.Interfaces;

// Repository interface for managing wallet data operations.
public interface IWalletRepository
{
    // Retrieves a wallet by its unique identifier.
    Task<Wallet?> GetByIdAsync(long walletId, CancellationToken cancellationToken = default);

    // Creates a new wallet and returns the created wallet.
    Task<Wallet?> CreateAsync(Wallet wallet, CancellationToken cancelationToken = default);

    // Updates an existing wallet.
    Task UpdateAsync(Wallet wallet, CancellationToken cancelationToken = default);

    // Retrieves all wallets.
    Task<List<Wallet>> GetAllAsync(CancellationToken cancellationtoken = default);

}
