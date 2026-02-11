namespace WalletApp.Gateway.Models
{
    //Represents the response from the European Central Bank (ECB) containing exchange rates.
    public class EcbResponse
    {
        //The date for which the exchange rates are applicable.
        public DateTime ReferenceDate { get; set; }

        //A list of exchange rates provided by the ECB.
        public List<ExchangeRate> Rates { get; set; } = new();
    }
}
