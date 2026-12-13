using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Wallets;

public sealed class WalletTests
{
    private readonly ApiFixture _api;

    public WalletTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task GetMyWallet_NewUser_HasOneAznAccountWithZeroBalance()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.GetAsync("/api/wallets/me", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var wallet = await response.Content.ReadFromJsonAsync<WalletBody>(cancellationToken);
        Assert.NotNull(wallet);
        Assert.Equal("Active", wallet.Status);
        var account = Assert.Single(wallet.Accounts);
        Assert.Equal("AZN", account.Currency);
        Assert.Equal(0, account.Balance);
    }

    [Fact]
    public async Task OpenAccount_Usd_Returns201WithZeroBalance()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.PostAsJsonAsync("/api/wallets/me/accounts", new { currency = "USD" }, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var account = await response.Content.ReadFromJsonAsync<AccountBody>(cancellationToken);
        Assert.NotNull(account);
        Assert.Equal("USD", account.Currency);
        Assert.Equal(0, account.Balance);
        var uri = response.Headers.Location;
        Assert.NotNull(uri);
        Assert.Equal("/api/wallets/me", uri.OriginalString);
    }

    [Fact]
    public async Task OpenAccount_SameCurrencyTwice_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        using var first = await OpenAccountAsync(client, "USD", cancellationToken);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await OpenAccountAsync(client, "USD", cancellationToken);

        await ProblemAssert.HasCodeAsync(second, HttpStatusCode.Conflict, "Account.AlreadyExists", cancellationToken);
    }

    [Fact]
    public async Task OpenAccount_Azn_Returns409BecauseEveryWalletStartsWithIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await OpenAccountAsync(client, "AZN", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Account.AlreadyExists", cancellationToken);
    }

    [Fact]
    public async Task OpenAccount_UnsupportedCurrency_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await OpenAccountAsync(client, "GBP", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Currency.NotSupported", cancellationToken);
    }

    [Fact]
    public async Task OpenAccount_CodeWithDigit_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await OpenAccountAsync(client, "US1", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
    }

    [Fact]
    public async Task OpenAccount_LowercaseCode_OpensUppercaseAccount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await OpenAccountAsync(client, "eur", cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var account = await response.Content.ReadFromJsonAsync<AccountBody>(cancellationToken);
        Assert.NotNull(account);
        Assert.Equal("EUR", account.Currency);
    }

    [Fact]
    public async Task OpenAccount_TwoRequestsAtTheSameTime_OnlyOneSucceeds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        var responses = await Task.WhenAll(
            OpenAccountAsync(client, "USD", cancellationToken),
            OpenAccountAsync(client, "USD", cancellationToken));

        var statusCodes = responses.Select(response => response.StatusCode).Order().ToArray();
        foreach (var response in responses)
        {
            response.Dispose();
        }

        HttpStatusCode[] expectedStatusCodes = [HttpStatusCode.Created, HttpStatusCode.Conflict];
        Assert.Equal(expectedStatusCodes, statusCodes);
        var wallet = await client.GetFromJsonAsync<WalletBody>("/api/wallets/me", cancellationToken);
        Assert.NotNull(wallet);
        Assert.Single(wallet.Accounts, account => account.Currency == "USD");
    }

    [Fact]
    public async Task GetMyWallet_AfterOpeningAccounts_ListsThemSortedByCurrency()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        using var usd = await OpenAccountAsync(client, "USD", cancellationToken);
        using var eur = await OpenAccountAsync(client, "EUR", cancellationToken);
        Assert.Equal(HttpStatusCode.Created, usd.StatusCode);
        Assert.Equal(HttpStatusCode.Created, eur.StatusCode);

        var wallet = await client.GetFromJsonAsync<WalletBody>("/api/wallets/me", cancellationToken);

        Assert.NotNull(wallet);
        string[] expectedCurrencies = ["AZN", "EUR", "USD"];
        Assert.Equal(expectedCurrencies, wallet.Accounts.Select(account => account.Currency));
    }

    private static Task<HttpResponseMessage> OpenAccountAsync(HttpClient client, string currency, CancellationToken cancellationToken) =>
        client.PostAsJsonAsync("/api/wallets/me/accounts", new { currency }, cancellationToken);
}
