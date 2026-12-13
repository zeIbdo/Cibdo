using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;

namespace Cibdo.IntegrationTests.Transfers;

public sealed class TransferTests
{
    private const string Azn = "AZN";
    private const string Usd = "USD";

    private readonly ApiFixture _api;

    public TransferTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Transfer_Valid_MovesMoneyAndReturns201()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);

        using var response = await TransferApi.SendAsync(senderClient, recipient.Username, Azn, 2_500, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transfer = await response.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);
        Assert.NotNull(transfer);
        Assert.Equal(recipient.Username, transfer.Recipient);
        Assert.Equal(Azn, transfer.Currency);
        Assert.Equal(2_500L, transfer.Amount);
        Assert.Equal("Completed", transfer.Status);
        Assert.Equal($"/api/transfers/{transfer.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(7_500L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(2_500L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_ToEmailInAnyLetterCase_Succeeds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(senderClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);

        using var response = await TransferApi.SendAsync(senderClient, recipient.Email.ToUpperInvariant(), Azn, 100, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Transfer_RecipientWithoutAccountInCurrency_OpensItAutomatically()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        using var openAccount = await senderClient.PostAsJsonAsync("/api/wallets/me/accounts", new { currency = Usd }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, openAccount.StatusCode);
        await TestDatabase.DepositAsync(_api, sender.Id, Usd, 5_000, cancellationToken);
        Assert.Null(await TransferApi.GetBalanceAsync(recipientClient, Usd, cancellationToken));

        using var response = await TransferApi.SendAsync(senderClient, recipient.Username, Usd, 1_500, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1_500L, await TransferApi.GetBalanceAsync(recipientClient, Usd, cancellationToken));
    }

    [Fact]
    public async Task Transfer_WithoutIdempotencyKey_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, TestUsers.NewUsername(), Azn, 100, idempotencyKey: null, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Idempotency.KeyMissing", cancellationToken);
    }

    [Fact]
    public async Task Transfer_UnknownRecipient_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, TestUsers.NewUsername(), Azn, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Transfer.RecipientNotFound", cancellationToken);
    }

    [Fact]
    public async Task Transfer_ToYourself_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, user.Username, Azn, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Transfer.SelfTransfer", cancellationToken);
    }

    [Fact]
    public async Task Transfer_UnsupportedCurrency_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, "GBP", 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Currency.NotSupported", cancellationToken);
    }

    [Fact]
    public async Task Transfer_ZeroAmount_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, Azn, 0, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
    }

    [Fact]
    public async Task Transfer_MoreThanBalance_Returns409AndMovesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);

        using var response = await TransferApi.SendAsync(senderClient, recipient.Username, Azn, 1_001, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Account.InsufficientBalance", cancellationToken);
        Assert.Equal(1_000L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_CurrencyYouHaveNoAccountIn_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, Usd, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Transfer.NoSourceAccount", cancellationToken);
    }

    [Fact]
    public async Task Transfer_AboveMaxPerTransfer_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, Azn, 100_001, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Transfer.AboveMaxPerTransfer", cancellationToken);
    }

    [Fact]
    public async Task Transfer_FromFrozenWallet_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, sender.Id, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, Azn, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Wallet.NotActive", cancellationToken);
    }

    [Fact]
    public async Task Transfer_ToFrozenWallet_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, recipient.Id, cancellationToken);

        using var response = await TransferApi.SendAsync(client, recipient.Username, Azn, 100, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Transfer.RecipientCannotReceive", cancellationToken);
    }

    [Fact]
    public async Task Transfer_SameKeyTwice_ReplaysTheFirstTransfer()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await TransferApi.SendAsync(client, recipient.Username, Azn, 1_000, key, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstTransfer = await first.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);

        using var retry = await TransferApi.SendAsync(client, recipient.Username, Azn, 1_000, key, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        Assert.Contains("true", retry.Headers.GetValues(TransferApi.IdempotentReplayedHeader));
        var retryTransfer = await retry.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);
        Assert.NotNull(firstTransfer);
        Assert.NotNull(retryTransfer);
        Assert.Equal(firstTransfer.Id, retryTransfer.Id);
        Assert.Equal(9_000L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_SameKeyWithDifferentAmount_Returns422()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 10_000, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await TransferApi.SendAsync(client, recipient.Username, Azn, 1_000, key, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var reused = await TransferApi.SendAsync(client, recipient.Username, Azn, 2_000, key, cancellationToken);

        await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "Idempotency.KeyReused", cancellationToken);
        Assert.Equal(9_000L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_WithNote_ReturnsTheTrimmedNote()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);

        using var response = await TransferApi.SendAsync(
            client, recipient.Username, Azn, 100, TransferApi.NewKey(), "  for dinner  ", cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transfer = await response.Content.ReadFromJsonAsync<TransferBody>(cancellationToken);
        Assert.NotNull(transfer);
        Assert.Equal("for dinner", transfer.Note);
    }

    [Fact]
    public async Task Transfer_NoteOver140Characters_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await TransferApi.SendAsync(
            client, recipient.Username, Azn, 100, TransferApi.NewKey(), new string('n', 141), cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
    }

    [Fact]
    public async Task Transfer_SameKeyWithDifferentNote_Returns422()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await TransferApi.SendAsync(client, recipient.Username, Azn, 100, key, "rent", cancellationToken);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var reused = await TransferApi.SendAsync(client, recipient.Username, Azn, 100, key, "gift", cancellationToken);

        await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "Idempotency.KeyReused", cancellationToken);
    }

    [Fact]
    public async Task Transfer_OverDailyLimit_Returns409UntilTwentyFourHoursPass()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = _api.CreateFactory(clock);
        using var client = factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000_000, cancellationToken);
        for (var transfer = 1; transfer <= 5; transfer++)
        {
            using var allowed = await TransferApi.SendAsync(client, recipient.Username, Azn, 100_000, cancellationToken);
            Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        }

        using var overLimit = await TransferApi.SendAsync(client, recipient.Username, Azn, 100_000, cancellationToken);
        clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));
        using var nextDay = await TransferApi.SendAsync(client, recipient.Username, Azn, 100_000, cancellationToken);

        await ProblemAssert.HasCodeAsync(overLimit, HttpStatusCode.Conflict, "Transfer.DailyLimitExceeded", cancellationToken);
        Assert.Equal(HttpStatusCode.Created, nextDay.StatusCode);
    }
}
