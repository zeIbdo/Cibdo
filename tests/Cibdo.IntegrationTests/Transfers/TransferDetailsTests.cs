using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Transfers;

public sealed class TransferDetailsTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public TransferDetailsTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task GetTransfer_BySenderAndByRecipient_ReturnsTheSameDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        var transferId = await SendAsync(senderClient, recipient.Username, "rent", cancellationToken);

        var asSender = await senderClient.GetFromJsonAsync<TransferDetailsBody>($"/api/transfers/{transferId}", cancellationToken);
        var asRecipient = await recipientClient.GetFromJsonAsync<TransferDetailsBody>($"/api/transfers/{transferId}", cancellationToken);

        Assert.NotNull(asSender);
        Assert.Equal(asSender, asRecipient);
        Assert.Equal(sender.Username, asSender.Sender);
        Assert.Equal(recipient.Username, asSender.Recipient);
        Assert.Equal(250L, asSender.Amount);
        Assert.Equal("rent", asSender.Note);
    }

    [Fact]
    public async Task GetTransfer_ByAnotherUser_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var strangerClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(senderClient, cancellationToken);
        await TestUsers.RegisterAndLoginAsync(strangerClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        var transferId = await SendAsync(senderClient, recipient.Username, note: null, cancellationToken);

        using var response = await strangerClient.GetAsync($"/api/transfers/{transferId}", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Transfer.NotFound", cancellationToken);
    }

    [Fact]
    public async Task GetTransfer_UnknownId_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.GetAsync($"/api/transfers/{Guid.CreateVersion7()}", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Transfer.NotFound", cancellationToken);
    }

    private static async Task<Guid> SendAsync(HttpClient client, string recipient, string? note, CancellationToken cancellationToken)
    {
        using var response = await TransferApi.SendAsync(client, recipient, Azn, 250, TransferApi.NewKey(), note, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var transfer = await response.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);
        Assert.NotNull(transfer);
        return transfer.Id;
    }
}
