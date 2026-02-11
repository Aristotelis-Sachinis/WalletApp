using WalletApp.Gateway.Models;

namespace WalletApp.Gateway.Interfaces
{
    // Contract for interacting with the European Central Bank (ECB) exchange rates API.

    public interface IEcbGateway
    {
        //Fetches the latest exchange rates from the ECB.
        Task<EcbResponse> GetLatestRatesAsync(CancellationToken cancellationToken = default);
    }
}
