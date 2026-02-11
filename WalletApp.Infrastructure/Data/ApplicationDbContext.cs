using Microsoft.EntityFrameworkCore;
using WalletApp.Domain.Entities;

namespace WalletApp.Infrastructure.Data
{
    // Database context for the application, managing entity sets and configurations.
    // Entities configured using Fluent API.
    // UTC timestamps are used for CreatedAt and UpdatedAt fields to ensure consistency.
    public class ApplicationDbContext : DbContext
    {
        // Constructor accepting DbContext options.
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSet properties expose our entities as queryable collections
        // DbSet for Wallet entities.
        public DbSet<Wallet> Wallets => Set<Wallet>();

        // DbSet for CurrencyRate entities.
        public DbSet<CurrencyRate> CurrencyRates => Set<CurrencyRate>();

        // Configures the entity models and their mappings to database tables.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Fluent API configurations for Wallet entity  
            modelBuilder.Entity<Wallet>(entity =>
            {
                entity.ToTable("Wallets");

                entity.HasKey(w => w.Id);

                // Primary key configuration with auto-increment.
                entity.Property(w => w.Id)
                .ValueGeneratedOnAdd();

                // Balance property configuration with precision.
                entity.Property(w => w.Balance)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

                // Currency property configuration with max length.
                entity.Property(w => w.Currency)
                .HasMaxLength(3)
                .IsRequired();
                // CreatedAt property configuration.
                entity.Property(w => w.CreatedAt)
                .IsRequired();
                // UpdatedAt property configuration.
                entity.Property(w => w.UpdatedAt)
                .IsRequired();

                // Index on Currency for optimized queries.
                entity.HasIndex(w => w.Currency);
            });


            // Fluent API configurations for CurrencyRate entity
            modelBuilder.Entity<CurrencyRate>(entity =>
            {
                // Table mapping
                entity.ToTable("CurrencyRates");

                // Primary key configuration
                entity.HasKey(cr => cr.Id);

                // Property configurations
                entity.Property(cr => cr.Id)
                .ValueGeneratedOnAdd();

                // Currency property configuration
                entity.Property(cr => cr.Currency)
                .HasMaxLength(3)
                .IsRequired();

                // Rate property configuration
                entity.Property(cr => cr.Rate)
                .HasColumnType("decimal(18,6)")
                .IsRequired();

                // Date property configuration
                entity.Property(cr => cr.Date)
                .HasColumnType("date")
                .IsRequired();

                // CreatedAt property configuration
                entity.Property(cr => cr.CreatedAt)
                .IsRequired();

                // UpdatedAt property configuration
                entity.Property(cr => cr.UpdatedAt)
                .IsRequired();
            });
        }

    }
}
