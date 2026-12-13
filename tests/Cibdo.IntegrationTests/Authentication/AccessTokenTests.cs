using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class AccessTokenTests
{
    private readonly ApiFixture _api;

    public AccessTokenTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task AccessToken_FromLogin_HasExpectedHeaderAndClaims()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        var session = await TestUsers.LoginAsync(client, user, cancellationToken);

        var header = JwtParts.ReadHeader(session.AccessToken);
        var payload = JwtParts.ReadPayload(session.AccessToken);
        Assert.Equal("RS256", (string?)header["alg"]);
        Assert.Equal("at+jwt", (string?)header["typ"]);
        Assert.Equal(TestSigningKey.Id, (string?)header["kid"]);
        Assert.Equal(user.Id.ToString(), (string?)payload["sub"]);
        Assert.Equal(user.Username, (string?)payload["preferred_username"]);
        Assert.Equal("User", (string?)payload["role"]);
        Assert.Equal("cibdo", (string?)payload["iss"]);
        Assert.Equal("cibdo-api", (string?)payload["aud"]);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401ProblemDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.GetAsync("/api/wallets/me", cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(response.Headers.WwwAuthenticate, challenge => challenge.Scheme == "Bearer");
    }

    [Fact]
    public async Task ProtectedEndpoint_TokenWithRoleChangedToAdmin_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        var parts = JwtParts.Split(session.AccessToken);
        var payload = JwtParts.ReadPayload(session.AccessToken);
        payload["role"] = "Admin";
        AuthApi.UseAccessToken(client, $"{parts[0]}.{JwtParts.Encode(payload)}.{parts[2]}");

        using var response = await client.GetAsync("/api/users/me", cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_UnsignedTokenWithAlgNone_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        var parts = JwtParts.Split(session.AccessToken);
        var header = JwtParts.ReadHeader(session.AccessToken);
        header["alg"] = "none";
        AuthApi.UseAccessToken(client, $"{JwtParts.Encode(header)}.{parts[1]}.");

        using var response = await client.GetAsync("/api/users/me", cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
