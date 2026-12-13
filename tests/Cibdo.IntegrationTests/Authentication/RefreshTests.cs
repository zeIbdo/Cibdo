using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class RefreshTests
{
    private readonly ApiFixture _api;

    public RefreshTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Refresh_ValidToken_ReturnsWorkingAccessTokenAndNewRefreshToken()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);

        using var response = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rotated = await AuthApi.ReadSessionAsync(response, cancellationToken);
        Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);

        AuthApi.UseAccessToken(client, rotated.AccessToken);
        using var me = await client.GetAsync("/api/users/me", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.PostAsync("/api/auth/refresh", content: null, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, "Auth.InvalidRefreshToken", cancellationToken);
    }

    [Fact]
    public async Task Refresh_UsedTokenWithinGracePeriod_Returns401ButKeepsTheSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        using var firstRefresh = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var rotated = await AuthApi.ReadSessionAsync(firstRefresh, cancellationToken);

        using var reuse = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);
        using var next = await AuthApi.RefreshAsync(client, rotated.RefreshToken, cancellationToken);

        await ProblemAssert.HasCodeAsync(reuse, HttpStatusCode.Unauthorized, "Auth.InvalidRefreshToken", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
    }

    [Fact]
    public async Task Refresh_UsedTokenAfterGracePeriod_EndsTheWholeSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = _api.CreateFactory(clock);
        using var client = factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        using var firstRefresh = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var rotated = await AuthApi.ReadSessionAsync(firstRefresh, cancellationToken);

        clock.Advance(TimeSpan.FromSeconds(31));
        using var reuse = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);
        using var next = await AuthApi.RefreshAsync(client, rotated.RefreshToken, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, next.StatusCode);
    }

    [Fact]
    public async Task Refresh_TokenOlderThanSevenDays_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = _api.CreateFactory(clock);
        using var client = factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);

        clock.Advance(TimeSpan.FromDays(7) + TimeSpan.FromSeconds(1));
        using var response = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, "Auth.InvalidRefreshToken", cancellationToken);
    }
}
