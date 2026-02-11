using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WalletApp.Domain.Entities;
using WalletApp.Domain.Interfaces;
using WalletApp.Domain.Strategies;
using WalletApp.Infrastructure.Services;


namespace WalletApp.Tests.Services
{
    // Unit tests for the WalletService class.
    // These tests cover wallet creation, balance adjustment, and balance retrieval functionalities.
    // They utilize Moq for mocking dependencies and FluentAssertions for assertions.
    public class WalletServiceTests
    {
        private readonly Mock<IWalletRepository> _mockWalletRepo;
        private readonly Mock<ICurrencyRateRepository> _mockCurrencyRateRepo;
        private readonly BalanceAdjustmentStrategyFactory _strategyFactory;
        private readonly Mock<ILogger<WalletService>> _mockLogger;
        private readonly WalletService _service;

        public WalletServiceTests()
        {
            _mockWalletRepo = new Mock<IWalletRepository>();
            _mockCurrencyRateRepo = new Mock<ICurrencyRateRepository>();
            _strategyFactory = new BalanceAdjustmentStrategyFactory();
            _mockLogger = new Mock<ILogger<WalletService>>();

            _service = new WalletService(
                _mockWalletRepo.Object,
                _mockCurrencyRateRepo.Object,
                _strategyFactory,
                _mockLogger.Object);
        }

        [Fact]
        public async Task CreateWalletAsync_ShouldCreateWallet_WhenValidCurrencyProvided()
        {
            var currency = "USD";
            var initialBalance = 100m;

            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync(currency, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyRate { Currency = currency, Rate = 1.0m });

            _mockWalletRepo
                .Setup(r => r.CreateAsync(It.IsAny<Wallet>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Wallet w, CancellationToken ct) => { w.Id = 1; return w; });

            var result = await _service.CreateWalletAsync(currency, initialBalance, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().Be(1);
            result.Currency.Should().Be(currency);
            result.Balance.Should().Be(initialBalance);

            _mockCurrencyRateRepo.Verify(
                r => r.GetLatestRateAsync(currency, It.IsAny<CancellationToken>()),
                Times.Once);

            _mockWalletRepo.Verify(
                r => r.CreateAsync(It.IsAny<Wallet>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateWalletAsync_ShouldThrowArgumentException_WhenCurrencyNotSupported()
        {
            var unsupportedCurrency = "XYZ";

            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync(unsupportedCurrency, It.IsAny<CancellationToken>()))
                .ReturnsAsync((CurrencyRate?)null);

            var act = async () => await _service.CreateWalletAsync(unsupportedCurrency, 0m, CancellationToken.None);
            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*not found*");
        }

        [Fact]
        public async Task AdjustWalletBalanceAsync_ShouldConvertCurrency_WhenDifferentCurrencyProvided()
        {
            var walletId = 1L;
            var wallet = new Wallet
            {
                Id = walletId,
                Balance = 100m,
                Currency = "EUR"
            };

            _mockWalletRepo
                .Setup(r => r.GetByIdAsync(walletId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(wallet);


            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync("USD", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyRate { Currency = "USD", Rate = 1.08m });

            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync("EUR", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyRate { Currency = "EUR", Rate = 1.00m });

            await _service.AdjustWalletBalanceAsync(walletId, 10.80m, "USD", "AddFunds", CancellationToken.None);

            wallet.Balance.Should().Be(110m);

            _mockWalletRepo.Verify(
                r => r.UpdateAsync(It.IsAny<Wallet>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetWalletBalanceAsync_ShouldConvertToTargetCurrency_WhenCurrencyParameterProvided()
        {
            var walletId = 1L;
            var wallet = new Wallet
            {
                Id = walletId,
                Balance = 100m,
                Currency = "EUR"
            };

            _mockWalletRepo
                .Setup(r => r.GetByIdAsync(walletId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(wallet);

            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync("EUR", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyRate { Currency = "EUR", Rate = 1.00m });

            _mockCurrencyRateRepo
                .Setup(r => r.GetLatestRateAsync("USD", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyRate { Currency = "USD", Rate = 1.08m });

            var result = await _service.GetWalletBalanceAsync(walletId, "USD", CancellationToken.None);

            result.OriginalBalance.Should().Be(100m);
            result.OriginalCurrency.Should().Be("EUR");
            result.ConvertedBalance.Should().Be(108m);
            result.ConvertedCurrency.Should().Be("USD");
        }
    }
}
