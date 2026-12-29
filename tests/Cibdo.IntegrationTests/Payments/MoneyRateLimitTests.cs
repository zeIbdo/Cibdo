using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Payments;

public sealed class MoneyRateLimitTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public MoneyRateLimitTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task MoneyRequests_MoreThanThirtyInAMinute_Return429OnEveryMoneyEndpoint()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await UseAllMoneyRequestsAsync(client, cancellationToken);

        using var transfer = await SendTransferAsync(client, cancellationToken);
        using var deposit = await SendDepositAsync(client, cancellationToken);
        using var withdrawal = await SendWithdrawalAsync(client, cancellationToken);

        await ProblemAssert.HasCodeAsync(transfer, HttpStatusCode.TooManyRequests, "RateLimit.Exceeded", cancellationToken);
        await ProblemAssert.HasCodeAsync(deposit, HttpStatusCode.TooManyRequests, "RateLimit.Exceeded", cancellationToken);
        await ProblemAssert.HasCodeAsync(withdrawal, HttpStatusCode.TooManyRequests, "RateLimit.Exceeded", cancellationToken);
    }

    [Fact]
    public async Task MoneyRequests_SameUserFromAnotherIp_IsStillBlocked()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        using var otherIpClient = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        otherIpClient.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        await UseAllMoneyRequestsAsync(client, cancellationToken);

        using var response = await SendTransferAsync(otherIpClient, cancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task MoneyRequests_AnotherUserOnTheSameIp_IsNotBlocked()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        using var otherUserClient = _api.Factory.CreateApiClient();
        otherUserClient.DefaultRequestHeaders.Remove(TestClientIpStartupFilter.HeaderName);
        otherUserClient.DefaultRequestHeaders.Add(
            TestClientIpStartupFilter.HeaderName,
            client.DefaultRequestHeaders.GetValues(TestClientIpStartupFilter.HeaderName));
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await TestUsers.RegisterAndLoginAsync(otherUserClient, cancellationToken);
        await UseAllMoneyRequestsAsync(client, cancellationToken);

        using var response = await SendTransferAsync(otherUserClient, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MoneyRequests_LimitReached_ReadingTheWalletStillWorks()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        await UseAllMoneyRequestsAsync(client, cancellationToken);

        Assert.Equal(0L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    private static async Task UseAllMoneyRequestsAsync(HttpClient client, CancellationToken cancellationToken)
    {
        for (var round = 1; round <= 10; round++)
        {
            using var transfer = await SendTransferAsync(client, cancellationToken);
            using var deposit = await SendDepositAsync(client, cancellationToken);
            using var withdrawal = await SendWithdrawalAsync(client, cancellationToken);

            Assert.Equal(HttpStatusCode.BadRequest, transfer.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, deposit.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, withdrawal.StatusCode);
        }
    }

    private static Task<HttpResponseMessage> SendTransferAsync(HttpClient client, CancellationToken cancellationToken) =>
        TransferApi.SendAsync(client, "nobody", Azn, 1, idempotencyKey: null, cancellationToken);

    private static Task<HttpResponseMessage> SendDepositAsync(HttpClient client, CancellationToken cancellationToken) =>
        PaymentApi.RequestDepositAsync(client, Azn, 1, idempotencyKey: null, cancellationToken);

    private static Task<HttpResponseMessage> SendWithdrawalAsync(HttpClient client, CancellationToken cancellationToken) =>
        PaymentApi.RequestWithdrawalAsync(client, Azn, 1, idempotencyKey: null, cancellationToken);
}
