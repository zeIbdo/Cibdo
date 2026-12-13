using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class RateLimitingTests
{
    private const int LoginAttemptsPerMinute = 10;

    private readonly ApiFixture _api;

    public RateLimitingTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Login_MoreThanTenAttemptsInAMinute_Returns429()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await UseAllLoginAttemptsAsync(client, cancellationToken);

        using var response = await AuthApi.LoginAsync(client, TestUsers.NewUsername(), TestUsers.Password, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.TooManyRequests, "RateLimit.Exceeded", cancellationToken);
        var retryAfter = response.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Login_LimitIsPerClientIp_OtherClientsAreNotBlocked()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var blockedClient = _api.Factory.CreateApiClient();
        using var otherClient = _api.Factory.CreateApiClient();
        await UseAllLoginAttemptsAsync(blockedClient, cancellationToken);

        using var response = await AuthApi.LoginAsync(otherClient, TestUsers.NewUsername(), TestUsers.Password, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task UseAllLoginAttemptsAsync(HttpClient client, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= LoginAttemptsPerMinute; attempt++)
        {
            using var response = await AuthApi.LoginAsync(client, TestUsers.NewUsername(), TestUsers.Password, cancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
