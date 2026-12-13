using System.Globalization;
using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Transactions;

public sealed class TransactionHistoryTests
{
    private const string Azn = "AZN";
    private const string Usd = "USD";

    private readonly ApiFixture _api;

    public TransactionHistoryTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task History_AfterTransfers_ShowsBothSidesNewestFirst()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);
        await SendAsync(senderClient, recipient.Username, 1_000, "rent", cancellationToken);
        await SendAsync(senderClient, recipient.Username, 2_000, note: null, cancellationToken);

        var senderHistory = await TransferApi.GetHistoryAsync(senderClient, "", cancellationToken);
        var recipientHistory = await TransferApi.GetHistoryAsync(recipientClient, "", cancellationToken);

        Assert.Null(senderHistory.NextCursor);
        Assert.Collection(
            senderHistory.Items,
            item => AssertItem(item, "Transfer", "out", 2_000, recipient.Username, note: null),
            item => AssertItem(item, "Transfer", "out", 1_000, recipient.Username, "rent"),
            item => AssertItem(item, "Deposit", "in", 10_000, counterparty: null, note: null));
        Assert.Collection(
            recipientHistory.Items,
            item => AssertItem(item, "Transfer", "in", 2_000, sender.Username, note: null),
            item => AssertItem(item, "Transfer", "in", 1_000, sender.Username, "rent"));
    }

    [Fact]
    public async Task History_WithLimit_PagesWithoutGapsOrDuplicates()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);
        for (var transfer = 1; transfer <= 5; transfer++)
        {
            await SendAsync(client, recipient.Username, transfer * 100, note: null, cancellationToken);
        }

        var firstPage = await TransferApi.GetHistoryAsync(client, "?limit=4", cancellationToken);
        Assert.NotNull(firstPage.NextCursor);
        var secondPage = await TransferApi.GetHistoryAsync(
            client, $"?limit=4&cursor={Uri.EscapeDataString(firstPage.NextCursor)}", cancellationToken);

        Assert.Equal(4, firstPage.Items.Count);
        Assert.Equal(2, secondPage.Items.Count);
        Assert.Null(secondPage.NextCursor);
        long[] expectedAmounts = [500, 400, 300, 200, 100, 10_000];
        Assert.Equal(expectedAmounts, firstPage.Items.Concat(secondPage.Items).Select(item => item.Amount));
    }

    [Fact]
    public async Task History_FilteredByDirectionAndType_ShowsOnlyMatchingItems()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);
        await SendAsync(client, recipient.Username, 700, note: null, cancellationToken);

        var outgoing = await TransferApi.GetHistoryAsync(client, "?direction=out", cancellationToken);
        var deposits = await TransferApi.GetHistoryAsync(client, "?type=deposit", cancellationToken);

        Assert.Equal(700L, Assert.Single(outgoing.Items).Amount);
        Assert.Equal(10_000L, Assert.Single(deposits.Items).Amount);
    }

    [Fact]
    public async Task History_FilteredByCurrency_ShowsOnlyThatCurrency()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        using var openAccount = await client.PostAsJsonAsync("/api/wallets/me/accounts", new { currency = Usd }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, openAccount.StatusCode);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Usd, 2_000, cancellationToken);

        var usdHistory = await TransferApi.GetHistoryAsync(client, "?currency=usd", cancellationToken);

        var item = Assert.Single(usdHistory.Items);
        Assert.Equal(Usd, item.Currency);
        Assert.Equal(2_000L, item.Amount);
    }

    [Fact]
    public async Task History_FromInTheFuture_IsEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000, cancellationToken);
        var tomorrow = DateTimeOffset.UtcNow.AddDays(1).ToString("O", CultureInfo.InvariantCulture);

        var history = await TransferApi.GetHistoryAsync(client, $"?from={Uri.EscapeDataString(tomorrow)}", cancellationToken);

        Assert.Empty(history.Items);
    }

    [Fact]
    public async Task History_OfAnotherUser_DoesNotIncludeTheirTransfers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var strangerClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(senderClient, cancellationToken);
        await TestUsers.RegisterAndLoginAsync(strangerClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        await SendAsync(senderClient, recipient.Username, 100, note: null, cancellationToken);

        var strangerHistory = await TransferApi.GetHistoryAsync(strangerClient, "", cancellationToken);

        Assert.Empty(strangerHistory.Items);
    }

    [Fact]
    public async Task History_FromWithBakuOffset_IsAcceptedAndConvertedToUtc()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000, cancellationToken);
        var anHourAgoInBaku = DateTimeOffset.UtcNow.AddHours(-1).ToOffset(TimeSpan.FromHours(4))
            .ToString("O", CultureInfo.InvariantCulture);

        var history = await TransferApi.GetHistoryAsync(client, $"?from={Uri.EscapeDataString(anHourAgoInBaku)}", cancellationToken);

        Assert.Single(history.Items);
    }

    [Theory]
    [InlineData("?limit=101")]
    [InlineData("?limit=0")]
    [InlineData("?direction=sideways")]
    [InlineData("?type=payment")]
    [InlineData("?currency=US1")]
    [InlineData("?cursor=broken")]
    public async Task History_InvalidQuery_Returns400(string queryString)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.GetAsync($"/api/wallets/me/transactions{queryString}", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
    }

    private static async Task SendAsync(HttpClient client, string recipient, long amount, string? note, CancellationToken cancellationToken)
    {
        using var response = await TransferApi.SendAsync(client, recipient, Azn, amount, TransferApi.NewKey(), note, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static void AssertItem(
        TransactionItemBody item,
        string type,
        string direction,
        long amount,
        string? counterparty,
        string? note)
    {
        Assert.Equal(type, item.Type);
        Assert.Equal(direction, item.Direction);
        Assert.Equal(amount, item.Amount);
        Assert.Equal(Azn, item.Currency);
        Assert.Equal(counterparty, item.Counterparty);
        Assert.Equal(note, item.Note);
        Assert.Equal("Completed", item.Status);
    }
}
