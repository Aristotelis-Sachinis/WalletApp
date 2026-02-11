using WalletApp.Gateway.Interfaces;
using WalletApp.Gateway.Models;
using System.Xml.Linq;

namespace WalletApp.Gateway
{
    // Implements the IEcbGateway interface to fetch and parse exchange rates from the European Central Bank (ECB).
    // This class uses HttpClient to make HTTP requests and LINQ to XML for parsing the XML response.
    public class EcbGateway : IEcbGateway
    {
        private readonly HttpClient _httpClient;
        private readonly string _ecbEndpoint;

        // XML namespaces used in the ECB response
        private static readonly XNamespace Gesmes = "http://www.gesmes.org/xml/2002-08-01";
        private static readonly XNamespace Ecb = "http://www.ecb.int/vocabulary/2002-08-01/eurofxref";

        public EcbGateway(HttpClient httpClient, string ecbEndpoint= "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml")
        {
            _httpClient = httpClient;
            _ecbEndpoint = ecbEndpoint;
        }

        public async Task<EcbResponse> GetLatestRatesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // Send HTTP GET request to the ECB endpoint
                var response = await _httpClient.GetAsync(_ecbEndpoint, cancellationToken);
                response.EnsureSuccessStatusCode();

                // Read the XML content from the response
                var xmlContent = await response.Content.ReadAsStringAsync(cancellationToken);

                // Parse the XML content and return the EcbResponse
                return ParseXmlResponse(xmlContent);
            }
            catch (HttpRequestException ex)
            {
                throw new HttpRequestException("Failed to fetch rates from ECB: " + ex);
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while processing the ECB response: " + ex);
            }
        }

        // Parses the XML response from the ECB and extracts exchange rates.
        private EcbResponse ParseXmlResponse(string xmlContent)
        {
            // Load the XML content into an XDocument
            var xDocument = XDocument.Parse(xmlContent);

            // Navigate to the Cube element containing the rates
            var cubeElement = xDocument.Root?
                .Element(Ecb + "Cube")?
                .Element(Ecb + "Cube");

            if (cubeElement == null)
            {
                throw new Exception("Invalid XML format: Missing Cube element.");
            }

            // Extract the reference date from the time attribute
            var referenceDateAttr = cubeElement.Attribute("time");
            if (referenceDateAttr == null || !DateTime.TryParse(referenceDateAttr.Value, out var referenceDate))
            {
                throw new Exception("Invalid XML format: Missing or invalid time attribute.");
            }

            // Extract exchange rates from the Cube elements
            // Use System.Globalization.CultureInfo.InvariantCulture for consistent decimal parsing
            var rates = cubeElement.Elements(Ecb + "Cube")
                .Select(e => new ExchangeRate
                {
                    Currency = e.Attribute("currency")?.Value ?? string.Empty,
                    Rate = decimal.Parse(e.Attribute("rate")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Date = referenceDate
                })
                .Where(rate => !string.IsNullOrEmpty(rate.Currency) && rate.Rate > 0)
                .ToList();

            // Add the base currency (EUR) with a rate of 1.0
            rates.Add(new ExchangeRate
            {
                Currency = "EUR",
                Rate = 1.0m,
                Date = referenceDate
            });

            return new EcbResponse
            {
                ReferenceDate = referenceDate,
                Rates = rates
            };
        }
    }
}
