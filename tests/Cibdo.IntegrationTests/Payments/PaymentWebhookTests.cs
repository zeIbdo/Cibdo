using System.Net;
using System.Security.Cryptography;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Payments;

public sealed class PaymentWebhookTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public PaymentWebhookTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Webhook_SignedWithAnotherSecret_Returns401AndMovesNoMoney()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var forged = WebhookDelivery.Create(
            PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id),
            key: RandomNumberGenerator.GetBytes(32));

        using var response = await PaymentApi.SendWebhookAsync(client, forged, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Pending", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Webhook_BodyChangedAfterSigning_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var declined = WebhookDelivery.Create(PaymentApi.WebhookBody(PaymentApi.DepositFailed, payment.Id));
        var tampered = declined with { Body = PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id) };

        using var response = await PaymentApi.SendWebhookAsync(client, tampered, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Theory]
    [InlineData(-6)]
    [InlineData(6)]
    public async Task Webhook_TimestampMoreThanFiveMinutesOff_Returns401(int minutes)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var replayed = WebhookDelivery.Create(
            PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id),
            sentAt: DateTimeOffset.UtcNow.AddMinutes(minutes));

        using var response = await PaymentApi.SendWebhookAsync(client, replayed, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_WithoutSignatureHeaders_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var content = new StringContent(PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, Guid.CreateVersion7()));

        using var response = await client.PostAsync(PaymentApi.WebhookPath, content, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_ForUnknownPaymentOrder_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var delivery = WebhookDelivery.Create(PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, Guid.CreateVersion7()));

        using var response = await PaymentApi.SendWebhookAsync(client, delivery, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Payment.NotFound", cancellationToken);
    }

    [Fact]
    public async Task Webhook_WithOtherProviderReference_Returns400AndMovesNoMoney()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var body = PaymentApi.WebhookBody(PaymentApi.DepositSucceeded, payment.Id, "fake_someone_else");

        using var response = await PaymentApi.SendWebhookAsync(client, WebhookDelivery.Create(body), cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Payment.EventDoesNotMatchOrder", cancellationToken);
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task Webhook_UnknownEventType_IsAcknowledgedAndIgnored()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);
        var delivery = WebhookDelivery.Create(PaymentApi.WebhookBody("deposit.refreshed", payment.Id));

        using var response = await PaymentApi.SendWebhookAsync(client, delivery, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Pending", (await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken)).Status);
    }

    [Fact]
    public async Task Webhook_SignedButNotJson_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await PaymentApi.SendWebhookAsync(client, WebhookDelivery.Create("not json"), cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Payment.InvalidWebhookPayload", cancellationToken);
    }
}
