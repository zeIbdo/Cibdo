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
}
