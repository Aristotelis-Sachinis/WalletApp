using WalletApp.Domain.Interfaces;
using WalletApp.Domain.Entities;
using WalletApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace WalletApp.Infrastructure.Data.Repositories
{
    // Repository implementation for managing wallet data operations.
    public class WalletRepository : IWalletRepository
    {
        private readonly ApplicationDbContext _context;

        public WalletRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // Retrieves a wallet by its unique identifier.
        public async Task<Wallet?> GetByIdAsync(long walletId, CancellationToken cancellationToken = default)
        {
            return await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId, cancellationToken);
        }

        // Creates a new wallet and returns the created wallet.
        public async Task<Wallet?> CreateAsync(Wallet wallet, CancellationToken cancelationToken)
        {
            _context.Wallets.Add(wallet);

            await _context.SaveChangesAsync(cancelationToken);

            return wallet;
        }

        // Retrieves all wallets.
        public async Task<List<Wallet>> GetAllAsync(CancellationToken cancellationtoken)
        {
            return await _context.Wallets
                .OrderByDescending(w => w.CreatedAt)
                .ToListAsync(cancellationtoken);
        }

        // Updates an existing wallet.
        public async Task UpdateAsync(Wallet wallet, CancellationToken cancelationToken)
        {
            _context.Wallets.Update(wallet);
            await _context.SaveChangesAsync(cancelationToken);
        }
    }
}
