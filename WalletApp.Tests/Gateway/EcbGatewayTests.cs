using FluentAssertions;

namespace WalletApp.Tests.Gateway
{
    // Integration tests for the EcbGateway to verify real API interactions.
    // These tests ensure that the gateway can successfully fetch and parse exchange rates from the ECB.
    public class EcbGatewayIntegrationTests
    {
        [Fact]
        public async Task GetLatestRatesAsync_ShouldReturnValidRates_FromRealEcbApi()
        {
            var httpClient = new HttpClient();
            var gateway = new WalletApp.Gateway.EcbGateway(httpClient);

            var response = await gateway.GetLatestRatesAsync();

            response.Should().NotBeNull();
            response.Rates.Should().NotBeEmpty();
            response.Rates.Should().Contain(r => r.Currency == "USD");
            response.Rates.Should().Contain(r => r.Currency == "GBP");
            response.Rates.Should().AllSatisfy(r =>
            {
                r.Currency.Should().NotBeNullOrEmpty();
                r.Rate.Should().BeGreaterThan(0);
            });
        }
    }
}
