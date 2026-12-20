using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Payments;

public sealed class DepositSettlementTests
{
    private const string Azn = "AZN";
    private const string Usd = "USD";

    private readonly ApiFixture _api;

    public DepositSettlementTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Deposit_ProviderConfirms_CreditsTheAccount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositSucceeded, payment.Id, cancellationToken);

        var settled = await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken);
        Assert.Equal("Succeeded", settled.Status);
        Assert.NotNull(settled.CompletedAt);
        Assert.Equal(5_000L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
        var history = await TransferApi.GetHistoryAsync(client, "", cancellationToken);
        var item = Assert.Single(history.Items);
        Assert.Equal("Deposit", item.Type);
        Assert.Equal("in", item.Direction);
        Assert.Null(item.Counterparty);
    }

    [Fact]
    public async Task Deposit_ProviderDeclines_FailsAndMovesNoMoney()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var body = PaymentApi.WebhookBody(PaymentApi.DepositFailed, payment.Id, FakePaymentProvider.ReferenceFor(payment.Id), "card_declined");

        using var response = await PaymentApi.SendWebhookAsync(client, WebhookDelivery.Create(body), cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var failed = await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken);
        Assert.Equal("Failed", failed.Status);
        Assert.Equal("card_declined", failed.FailureCode);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Deposit_SameWebhookDeliveredTwice_CreditsOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var delivery = WebhookDelivery.Create(PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id));

        using var first = await PaymentApi.SendWebhookAsync(client, delivery, cancellationToken);
        using var second = await PaymentApi.SendWebhookAsync(client, delivery, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(5_000L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Deposit_TwoSuccessEventsForOneOrder_CreditsOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositSucceeded, payment.Id, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositSucceeded, payment.Id, cancellationToken);

        Assert.Equal(5_000L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Deposit_SuccessArrivingAfterFailure_ChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);

        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositFailed, payment.Id, cancellationToken);
        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositSucceeded, payment.Id, cancellationToken);

        Assert.Equal("Failed", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Deposit_InCurrencyWithoutAccount_OpensTheAccount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Usd, 2_000, cancellationToken);
        Assert.Null(await TransferApi.GetBalanceAsync(client, Usd, cancellationToken));

        await PaymentApi.ConfirmAsync(client, PaymentApi.DepositSucceeded, payment.Id, cancellationToken);

        Assert.Equal(2_000L, await TransferApi.GetBalanceAsync(client, Usd, cancellationToken));
    }
}
