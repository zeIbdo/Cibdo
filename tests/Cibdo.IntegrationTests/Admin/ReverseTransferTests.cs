using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Admin;

public sealed class ReverseTransferTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public ReverseTransferTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Reverse_FrozenRecipientHasTheMoney_RefundsTheSenderAndIsAudited()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        var transfer = await SendFiftyAsync(senderClient, sender, recipient, cancellationToken);
        using var freeze = await adminClient.PostAsJsonAsync(
            $"/api/admin/users/{recipient.Id}/wallet/freeze",
            new { reason = "Scam" },
            cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, freeze.StatusCode);

        using var response = await ReverseAsync(adminClient, transfer.Id, coverShortfall: false, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reversal = await response.Content.ReadFromJsonAsync<ReverseTransferBody>(cancellationToken);
        Assert.NotNull(reversal);
        Assert.Equal(50L, reversal.TakenFromRecipient);
        Assert.Equal(0L, reversal.CoveredByCibdo);
        Assert.Equal(50L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
        var audit = await adminClient.GetFromJsonAsync<AuditPageBody>($"/api/admin/users/{recipient.Id}/audit", cancellationToken);
        Assert.NotNull(audit);
        Assert.Equal("TransferReversed", audit.Items[0].Action);
        Assert.Equal(transfer.Id, audit.Items[0].LedgerTransactionId);
    }

    [Fact]
    public async Task Reverse_MoneySpentAndNotCovered_Returns409AndMovesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        var transfer = await SendFiftyAsync(senderClient, sender, recipient, cancellationToken);
        using var spent = await PaymentApi.RequestWithdrawalAsync(recipientClient, Azn, 40, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, spent.StatusCode);

        using var response = await ReverseAsync(adminClient, transfer.Id, coverShortfall: false, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Ledger.RecipientBalanceTooLow", cancellationToken);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(10L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Reverse_MoneySpentAndCovered_RefundsTheSenderInFull()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        var transfer = await SendFiftyAsync(senderClient, sender, recipient, cancellationToken);
        using var spent = await PaymentApi.RequestWithdrawalAsync(recipientClient, Azn, 40, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, spent.StatusCode);

        using var response = await ReverseAsync(adminClient, transfer.Id, coverShortfall: true, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reversal = await response.Content.ReadFromJsonAsync<ReverseTransferBody>(cancellationToken);
        Assert.NotNull(reversal);
        Assert.Equal(50L, reversal.Refunded);
        Assert.Equal(10L, reversal.TakenFromRecipient);
        Assert.Equal(40L, reversal.CoveredByCibdo);
        Assert.Equal(50L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Reverse_FiveAtOnce_RefundsOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        var transfer = await SendFiftyAsync(senderClient, sender, recipient, cancellationToken);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => ReverseAsync(adminClient, transfer.Id, coverShortfall: true, cancellationToken)));
        var statusCodes = responses.Select(response => response.StatusCode).ToList();
        foreach (var response in responses)
        {
            response.Dispose();
        }

        Assert.Equal(1, statusCodes.Count(statusCode => statusCode == HttpStatusCode.OK));
        Assert.Equal(4, statusCodes.Count(statusCode => statusCode == HttpStatusCode.Conflict));
        Assert.Equal(50L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Reverse_UnknownTransfer_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);

        using var response = await ReverseAsync(client, Guid.CreateVersion7(), coverShortfall: false, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Transfer.NotFound", cancellationToken);
    }

    private async Task<TransferBody> SendFiftyAsync(
        HttpClient senderClient,
        TestUser sender,
        TestUser recipient,
        CancellationToken cancellationToken)
    {
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 50, cancellationToken);
        using var response = await TransferApi.SendAsync(senderClient, recipient.Username, Azn, 50, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<TransferBody>(cancellationToken)
            ?? throw new InvalidOperationException("The transfer response has no body.");
    }

    private static Task<HttpResponseMessage> ReverseAsync(
        HttpClient client,
        Guid transferId,
        bool coverShortfall,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            $"/api/admin/transfers/{transferId}/reverse",
            new { reason = "Scam", coverShortfall },
            cancellationToken);
}
