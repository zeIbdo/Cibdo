using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class LogoutTests
{
    private readonly ApiFixture _api;

    public LogoutTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Logout_ValidSession_DeletesCookieAndEndsTheSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);

        using var response = await AuthApi.LogoutAsync(client, session.RefreshToken, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var deletedCookie = AuthApi.FindRefreshCookie(response);
        Assert.NotNull(deletedCookie);
        Assert.True(deletedCookie.Expires < DateTimeOffset.UtcNow);

        using var refresh = await AuthApi.RefreshAsync(client, session.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutCookie_Returns204()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.PostAsync("/api/auth/logout", content: null, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task LogoutAll_EndsEverySessionOfTheUser()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var laptop = await TestUsers.LoginAsync(client, user, cancellationToken);
        var phone = await TestUsers.LoginAsync(client, user, cancellationToken);
        AuthApi.UseAccessToken(client, laptop.AccessToken);

        using var response = await client.PostAsync("/api/auth/logout-all", content: null, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var laptopRefresh = await AuthApi.RefreshAsync(client, laptop.RefreshToken, cancellationToken);
        using var phoneRefresh = await AuthApi.RefreshAsync(client, phone.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, laptopRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, phoneRefresh.StatusCode);
    }

    [Fact]
    public async Task LogoutAll_DoesNotEndSessionsOfOtherUsers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var otherUser = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        var otherSession = await TestUsers.LoginAsync(client, otherUser, cancellationToken);
        AuthApi.UseAccessToken(client, session.AccessToken);

        using var response = await client.PostAsync("/api/auth/logout-all", content: null, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var otherRefresh = await AuthApi.RefreshAsync(client, otherSession.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, otherRefresh.StatusCode);
    }
}
