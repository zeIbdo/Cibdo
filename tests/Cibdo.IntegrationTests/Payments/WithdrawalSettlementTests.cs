using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;

namespace Cibdo.IntegrationTests.Payments;

public sealed class WithdrawalSettlementTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public WithdrawalSettlementTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Withdrawal_ProviderConfirms_CompletesWithoutMovingMoneyAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalSucceeded, payment.Id, cancellationToken);

        Assert.Equal("Succeeded", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(20L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
        var history = await TransferApi.GetHistoryAsync(client, "", cancellationToken);
        var item = Assert.Single(history.Items, i => i.Type == "Withdrawal");
        Assert.Equal("Completed", item.Status);
    }

    [Fact]
    public async Task Withdrawal_ProviderFails_ReturnsTheMoneyWithAReversal()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);
        var body = PaymentApi.WebhookBody(PaymentApi.WithdrawalFailed, payment.Id, FakePaymentProvider.ReferenceFor(payment.Id), "account_closed");

        using var response = await PaymentApi.SendWebhookAsync(client, WebhookDelivery.Create(body), cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var failed = await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken);
        Assert.Equal("Failed", failed.Status);
        Assert.Equal("account_closed", failed.FailureCode);
        Assert.Equal(100L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
        var history = await TransferApi.GetHistoryAsync(client, "", cancellationToken);
        var withdrawal = Assert.Single(history.Items, i => i.Type == "Withdrawal");
        Assert.Equal("Reversed", withdrawal.Status);
        var reversal = Assert.Single(history.Items, i => i.Type == "Reversal");
        Assert.Equal("in", reversal.Direction);
        Assert.Equal(80L, reversal.Amount);
    }

    [Fact]
    public async Task Withdrawal_TwoFailureEvents_ReturnTheMoneyOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);

        Assert.Equal(100L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_SuccessArrivingAfterFailure_ChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalSucceeded, payment.Id, cancellationToken);

        Assert.Equal("Failed", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(100L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_FailureArrivingAfterSuccess_ChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalSucceeded, payment.Id, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);

        Assert.Equal("Succeeded", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(20L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_WalletFrozenWhilePending_StillGetsTheMoneyBack()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, user.Id, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);

        Assert.Equal(100L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_DepositEvent_Returns400AndChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 100, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 80, cancellationToken);
        var delivery = WebhookDelivery.Create(PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id));

        using var response = await PaymentApi.SendWebhookAsync(client, delivery, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Payment.EventDoesNotMatchOrder", cancellationToken);
        Assert.Equal("Pending", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(20L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Withdrawal_Failed_NoLongerCountsTowardsTheDailyLimit()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = _api.CreateFactory(new FakeTimeProvider(DateTimeOffset.UtcNow));
        using var client = factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000_000, cancellationToken);
        var payment = await PaymentApi.StartWithdrawalAsync(client, Azn, 100_000, cancellationToken);
        for (var withdrawal = 1; withdrawal <= 4; withdrawal++)
        {
            await PaymentApi.StartWithdrawalAsync(client, Azn, 100_000, cancellationToken);
        }

        using var overLimit = await PaymentApi.RequestWithdrawalAsync(client, Azn, 100_000, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.WithdrawalFailed, payment.Id, cancellationToken);
        using var afterReversal = await PaymentApi.RequestWithdrawalAsync(client, Azn, 100_000, cancellationToken);

        await ProblemAssert.HasCodeAsync(overLimit, HttpStatusCode.Conflict, "Withdrawal.DailyLimitExceeded", cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, afterReversal.StatusCode);
    }
}
