using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;

namespace Cibdo.IntegrationTests.Payments;

public sealed class WithdrawalRequestTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public WithdrawalRequestTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Withdrawal_Valid_HoldsTheMoneyAndReturns202()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, Azn, 80, cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken);
        Assert.NotNull(payment);
        Assert.Equal("Withdrawal", payment.Type);
        Assert.Equal("Pending", payment.Status);
        Assert.Equal($"/api/payments/{payment.Id}", response.Headers.Location?.OriginalString);
        Assert.True(_api.Factory.PaymentProvider.WasAskedToPayOut(payment.Id));
        Assert.Equal(20L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
        var history = await TransferApi.GetHistoryAsync(client, "", cancellationToken);
        var item = Assert.Single(history.Items, i => i.Type == "Withdrawal");
        Assert.Equal("out", item.Direction);
        Assert.Equal("Pending", item.Status);
    }

    [Fact]
    public async Task Withdrawal_MoreThanBalance_Returns409AndMovesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, Azn, 101, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Account.InsufficientBalance", cancellationToken);
        Assert.Equal(100L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_TwoAtOnceWithMoneyForOne_OnlyOneSucceeds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);

        var responses = await Task.WhenAll(
            PaymentApi.RequestWithdrawalAsync(client, Azn, 80, cancellationToken),
            PaymentApi.RequestWithdrawalAsync(client, Azn, 80, cancellationToken));
        var statusCodes = responses.Select(response => response.StatusCode).ToList();
        foreach (var response in responses)
        {
            response.Dispose();
        }

        Assert.Single(statusCodes, HttpStatusCode.Accepted);
        Assert.Single(statusCodes, HttpStatusCode.Conflict);
        Assert.Equal(20L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_SameKeyAtOnce_HoldsTheMoneyOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var key = TransferApi.NewKey();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => PaymentApi.RequestWithdrawalAsync(client, Azn, 10, key, cancellationToken)));
        var statusCodes = responses.Select(response => response.StatusCode).ToList();
        foreach (var response in responses)
        {
            response.Dispose();
        }

        Assert.All(statusCodes, statusCode => Assert.Equal(HttpStatusCode.Accepted, statusCode));
        Assert.Equal(90L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_SameKeyWithDifferentAmount_Returns422()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await PaymentApi.RequestWithdrawalAsync(client, Azn, 10, key, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        using var reused = await PaymentApi.RequestWithdrawalAsync(client, Azn, 20, key, cancellationToken);

        await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "Idempotency.KeyReused", cancellationToken);
        Assert.Equal(90L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_KeyAlreadyUsedByATransfer_Returns422AndMovesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        var key = TransferApi.NewKey();
        using var transfer = await TransferApi.SendAsync(client, recipient.Username, Azn, 10, key, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, transfer.StatusCode);

        using var reused = await PaymentApi.RequestWithdrawalAsync(client, Azn, 10, key, cancellationToken);

        await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "Idempotency.KeyReused", cancellationToken);
        Assert.Equal(90L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_WithoutIdempotencyKey_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, Azn, 10, idempotencyKey: null, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Idempotency.KeyMissing", cancellationToken);
    }

    [Fact]
    public async Task Withdrawal_FromFrozenWallet_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, user.Id, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, Azn, 10, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Wallet.NotActive", cancellationToken);
    }

    [Fact]
    public async Task Withdrawal_CurrencyWithoutAccount_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, "USD", 10, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Withdrawal.NoSourceAccount", cancellationToken);
    }

    [Fact]
    public async Task Withdrawal_AboveMaxPerWithdrawal_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 200_000, cancellationToken);

        using var response = await PaymentApi.RequestWithdrawalAsync(client, Azn, 100_001, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Withdrawal.AboveMaxPerWithdrawal", cancellationToken);
    }

    [Fact]
    public async Task Withdrawal_SharesTheDailyLimitWithTransfers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = _api.CreateFactory(clock);
        using var client = factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000_000, cancellationToken);
        for (var transfer = 1; transfer <= 4; transfer++)
        {
            using var sent = await TransferApi.SendAsync(client, recipient.Username, Azn, 100_000, cancellationToken);
            Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
        }

        using var withdrawal = await PaymentApi.RequestWithdrawalAsync(client, Azn, 100_000, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, withdrawal.StatusCode);
        using var secondWithdrawal = await PaymentApi.RequestWithdrawalAsync(client, Azn, 1, cancellationToken);
        using var oneMoreTransfer = await TransferApi.SendAsync(client, recipient.Username, Azn, 1, cancellationToken);

        await ProblemAssert.HasCodeAsync(secondWithdrawal, HttpStatusCode.Conflict, "Withdrawal.DailyLimitExceeded", cancellationToken);
        await ProblemAssert.HasCodeAsync(oneMoreTransfer, HttpStatusCode.Conflict, "Transfer.DailyLimitExceeded", cancellationToken);
    }
}
