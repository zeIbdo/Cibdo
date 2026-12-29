using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Admin;

public sealed class FreezeWalletTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public FreezeWalletTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Freeze_ActiveWallet_BlocksMoneyAndIsAudited()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var userClient = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var user = await TestUsers.RegisterAndLoginAsync(userClient, cancellationToken);

        using var response = await SendAsync(adminClient, user.Id, "freeze", "Reported as stolen", cancellationToken);
        using var deposit = await PaymentApi.RequestDepositAsync(userClient, Azn, 100, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await ProblemAssert.HasCodeAsync(deposit, HttpStatusCode.Conflict, "Wallet.NotActive", cancellationToken);
        var audit = (await GetAuditAsync(adminClient, user.Id, "", cancellationToken)).Items;
        var entry = Assert.Single(audit);
        Assert.Equal("WalletFrozen", entry.Action);
        Assert.Equal(admin.Username, entry.Admin);
        Assert.Equal("Reported as stolen", entry.Reason);
    }

    [Fact]
    public async Task Unfreeze_FrozenWallet_WorksAgainAndIsAudited()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var userClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var user = await TestUsers.RegisterAndLoginAsync(userClient, cancellationToken);
        using var freeze = await SendAsync(adminClient, user.Id, "freeze", "Check", cancellationToken);

        using var unfreeze = await SendAsync(adminClient, user.Id, "unfreeze", "Owner confirmed", cancellationToken);
        using var deposit = await PaymentApi.RequestDepositAsync(userClient, Azn, 100, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, unfreeze.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, deposit.StatusCode);
        var audit = (await GetAuditAsync(adminClient, user.Id, "", cancellationToken)).Items;
        Assert.Equal(["WalletUnfrozen", "WalletFrozen"], audit.Select(entry => entry.Action));
    }

    [Fact]
    public async Task Freeze_AlreadyFrozen_Returns409AndAddsNoAuditEntry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var userClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var user = await TestUsers.RegisterAndLoginAsync(userClient, cancellationToken);
        using var first = await SendAsync(adminClient, user.Id, "freeze", "Check", cancellationToken);

        using var second = await SendAsync(adminClient, user.Id, "freeze", "Again", cancellationToken);

        await ProblemAssert.HasCodeAsync(second, HttpStatusCode.Conflict, "Wallet.AlreadyFrozen", cancellationToken);
        var audit = (await GetAuditAsync(adminClient, user.Id, "", cancellationToken)).Items;
        Assert.Single(audit);
    }

    [Fact]
    public async Task Freeze_WithoutReason_Returns400AndChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var userClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var user = await TestUsers.RegisterAndLoginAsync(userClient, cancellationToken);

        using var response = await SendAsync(adminClient, user.Id, "freeze", " ", cancellationToken);
        using var deposit = await PaymentApi.RequestDepositAsync(userClient, Azn, 100, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, deposit.StatusCode);
    }

    [Fact]
    public async Task GetUserAudit_FollowingTheCursor_ReturnsEveryEntryOnceNewestFirst()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        using var first = await SendAsync(client, user.Id, "freeze", "1", cancellationToken);
        using var second = await SendAsync(client, user.Id, "unfreeze", "2", cancellationToken);
        using var third = await SendAsync(client, user.Id, "freeze", "3", cancellationToken);

        var firstPage = await GetAuditAsync(client, user.Id, "?limit=2", cancellationToken);
        var secondPage = await GetAuditAsync(client, user.Id, $"?limit=2&cursor={firstPage.NextCursor}", cancellationToken);

        Assert.Equal(["3", "2"], firstPage.Items.Select(entry => entry.Reason));
        Assert.Equal(["1"], secondPage.Items.Select(entry => entry.Reason));
        Assert.Null(secondPage.NextCursor);
    }

    [Theory]
    [InlineData("?limit=0")]
    [InlineData("?limit=101")]
    [InlineData("?cursor=broken")]
    public async Task GetUserAudit_InvalidPaging_Returns400(string queryString)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);

        using var response = await client.GetAsync($"/api/admin/users/{admin.Id}/audit{queryString}", cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Freeze_NormalUser_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await SendAsync(client, user.Id, "freeze", "Check", cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<AuditPageBody> GetAuditAsync(
        HttpClient client,
        Guid userId,
        string queryString,
        CancellationToken cancellationToken) =>
        await client.GetFromJsonAsync<AuditPageBody>($"/api/admin/users/{userId}/audit{queryString}", cancellationToken)
            ?? throw new InvalidOperationException("The audit response has no body.");

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        Guid userId,
        string action,
        string reason,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync($"/api/admin/users/{userId}/wallet/{action}", new { reason }, cancellationToken);
}
