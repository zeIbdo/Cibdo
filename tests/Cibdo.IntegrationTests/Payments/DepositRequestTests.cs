using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Payments;

public sealed class DepositRequestTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public DepositRequestTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Deposit_Requested_Returns202AndWaitsForTheProvider()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken);
        Assert.NotNull(payment);
        Assert.Equal("Deposit", payment.Type);
        Assert.Equal("Pending", payment.Status);
        Assert.Equal(Azn, payment.Currency);
        Assert.Equal(5_000L, payment.Amount);
        Assert.Null(payment.CompletedAt);
        Assert.Equal($"/api/payments/{payment.Id}", response.Headers.Location?.OriginalString);
        Assert.True(_api.Factory.PaymentProvider.WasAskedFor(payment.Id));
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    [Fact]
    public async Task GetPayment_Owner_SeesTheOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(client, Azn, 5_000, cancellationToken);

        var fetched = await PaymentApi.GetPaymentAsync(client, payment.Id, cancellationToken);

        Assert.Equal(payment.Id, fetched.Id);
        Assert.Equal("Pending", fetched.Status);
    }

    [Fact]
    public async Task Deposit_WithoutIdempotencyKey_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, idempotencyKey: null, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Idempotency.KeyMissing", cancellationToken);
    }

    [Fact]
    public async Task Deposit_UnsupportedCurrency_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await PaymentApi.RequestDepositAsync(client, "XYZ", 5_000, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Currency.NotSupported", cancellationToken);
    }

    [Fact]
    public async Task Deposit_SameKeyAgain_ReturnsTheSameOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, key, cancellationToken);
        var firstPayment = await first.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken);

        using var retry = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, key, cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, retry.StatusCode);
        Assert.Contains("true", retry.Headers.GetValues(TransferApi.IdempotentReplayedHeader));
        var retryPayment = await retry.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken);
        Assert.NotNull(firstPayment);
        Assert.NotNull(retryPayment);
        Assert.Equal(firstPayment.Id, retryPayment.Id);
    }

    [Fact]
    public async Task Deposit_SameKeyWithDifferentAmount_Returns422()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var key = TransferApi.NewKey();
        using var first = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, key, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        using var reused = await PaymentApi.RequestDepositAsync(client, Azn, 6_000, key, cancellationToken);

        await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "Idempotency.KeyReused", cancellationToken);
    }

    [Fact]
    public async Task Deposit_IntoFrozenWallet_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestDatabase.FreezeWalletAsync(_api, user.Id, cancellationToken);

        using var response = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "Wallet.NotActive", cancellationToken);
    }

    [Fact]
    public async Task Deposit_WithoutLogin_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await PaymentApi.RequestDepositAsync(client, Azn, 5_000, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetPayment_OfAnotherUser_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var ownerClient = _api.Factory.CreateApiClient();
        using var strangerClient = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(ownerClient, cancellationToken);
        await TestUsers.RegisterAndLoginAsync(strangerClient, cancellationToken);
        var payment = await PaymentApi.StartDepositAsync(ownerClient, Azn, 5_000, cancellationToken);

        using var response = await strangerClient.GetAsync($"/api/payments/{payment.Id}", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "Payment.NotFound", cancellationToken);
    }
}
