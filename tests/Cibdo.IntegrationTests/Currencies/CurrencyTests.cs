using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Currencies;

public sealed class CurrencyTests
{
    private readonly ApiFixture _api;

    public CurrencyTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task GetCurrencies_WithoutToken_ReturnsActiveCurrenciesSortedByCode()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.GetAsync("/api/currencies", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var currencies = await response.Content.ReadFromJsonAsync<List<CurrencyBody>>(cancellationToken);
        CurrencyBody[] expected = [new("AZN", 2), new("EUR", 2), new("USD", 2)];
        Assert.Equal(expected, currencies);
    }
}
