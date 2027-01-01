using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Admin;

public sealed class OwnAccountTests
{
    private const string Azn = "AZN";
    private const string OwnAccount = "Audit.OwnAccount";

    private readonly ApiFixture _api;

    public OwnAccountTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Freeze_OwnWallet_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);

        using var response = await client.PostAsJsonAsync(
            $"/api/admin/users/{admin.Id}/wallet/freeze",
            new { reason = "Test" },
            cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, OwnAccount, cancellationToken);
    }

    [Fact]
    public async Task Unfreeze_OwnFrozenWallet_Returns403AndStaysFrozen()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, admin.Id, cancellationToken);

        using var response = await client.PostAsJsonAsync(
            $"/api/admin/users/{admin.Id}/wallet/unfreeze",
            new { reason = "I am fine" },
            cancellationToken);
        using var deposit = await PaymentApi.RequestDepositAsync(client, Azn, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, OwnAccount, cancellationToken);
        await ProblemAssert.HasCodeAsync(deposit, HttpStatusCode.Conflict, "Wallet.NotActive", cancellationToken);
    }

    [Fact]
    public async Task ChangeTier_OwnAccount_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);

        using var response = await client.PostAsJsonAsync(
            $"/api/admin/users/{admin.Id}/tier",
            new { tier = "Verified", reason = "Higher limits" },
            cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, OwnAccount, cancellationToken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reverse_OwnTransfer_Returns403AndMovesNothing(bool adminIsSender)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var friendClient = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var friend = await TestUsers.RegisterAndLoginAsync(friendClient, cancellationToken);
        var (senderClient, sender) = adminIsSender ? (adminClient, admin) : (friendClient, friend);
        var (recipientClient, recipient) = adminIsSender ? (friendClient, friend) : (adminClient, admin);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 50, cancellationToken);
        using var send = await TransferApi.SendAsync(senderClient, recipient.Username, Azn, 50, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, send.StatusCode);
        var transfer = await send.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);
        Assert.NotNull(transfer);

        using var response = await adminClient.PostAsJsonAsync(
            $"/api/admin/transfers/{transfer.Id}/reverse",
            new { reason = "Scam", coverShortfall = true },
            cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, OwnAccount, cancellationToken);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(50L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }
}
