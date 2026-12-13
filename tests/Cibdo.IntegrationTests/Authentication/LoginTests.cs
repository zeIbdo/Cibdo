using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;
using Microsoft.Net.Http.Headers;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class LoginTests
{
    private const string WrongPassword = "Wrong123!";

    private readonly ApiFixture _api;

    public LoginTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsAccessTokenAndSecureRefreshCookie()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TokenBody>(cancellationToken);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrEmpty(body.AccessToken));

        var cookie = AuthApi.FindRefreshCookie(response);
        Assert.NotNull(cookie);
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/auth", cookie.Path.ToString());
        Assert.NotNull(cookie.Expires);
        var expectedExpiry = DateTimeOffset.UtcNow.AddDays(7);
        Assert.InRange(cookie.Expires.Value, expectedExpiry.AddMinutes(-1), expectedExpiry.AddMinutes(1));
    }

    [Fact]
    public async Task Login_WithEmailInUpperCase_Succeeds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await AuthApi.LoginAsync(client, user.Email.ToUpperInvariant(), user.Password, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownUser_ReturnTheSameError()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var wrongPassword = await AuthApi.LoginAsync(client, user.Username, WrongPassword, cancellationToken);
        using var unknownUser = await AuthApi.LoginAsync(client, TestUsers.NewUsername(), user.Password, cancellationToken);

        var wrongPasswordProblem = await ProblemAssert.HasCodeAsync(
            wrongPassword, HttpStatusCode.Unauthorized, "Auth.InvalidCredentials", cancellationToken);
        var unknownUserProblem = await ProblemAssert.HasCodeAsync(
            unknownUser, HttpStatusCode.Unauthorized, "Auth.InvalidCredentials", cancellationToken);
        Assert.Equal(wrongPasswordProblem.Detail, unknownUserProblem.Detail);
    }

    [Fact]
    public async Task Login_WithPreviousRefreshCookie_EndsThePreviousSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var previous = await TestUsers.LoginAsync(client, user, cancellationToken);

        using var login = await AuthApi.LoginAsync(client, user.Username, user.Password, previous.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var current = await AuthApi.ReadSessionAsync(login, cancellationToken);

        using var previousRefresh = await AuthApi.RefreshAsync(client, previous.RefreshToken, cancellationToken);
        using var currentRefresh = await AuthApi.RefreshAsync(client, current.RefreshToken, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, previousRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.OK, currentRefresh.StatusCode);
    }

    [Fact]
    public async Task Login_FiveWrongPasswordsAtTheSameTime_StillLocksTheAccount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => AuthApi.LoginAsync(client, user.Username, WrongPassword, cancellationToken)));
        var statusCodes = responses.Select(response => response.StatusCode).ToArray();
        foreach (var response in responses)
        {
            response.Dispose();
        }

        Assert.All(statusCodes, statusCode => Assert.Equal(HttpStatusCode.Unauthorized, statusCode));
        using var correctPassword = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, correctPassword.StatusCode);
    }

    [Fact]
    public async Task Login_FiveWrongPasswords_LocksAccountForFifteenMinutes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = _api.CreateFactory(clock);
        using var client = factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var wrong = await AuthApi.LoginAsync(client, user.Username, WrongPassword, cancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        using var whileLocked = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, whileLocked.StatusCode);

        clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));

        using var afterLockout = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, afterLockout.StatusCode);
    }
}
