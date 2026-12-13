using System.Net;
using System.Net.Http.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record TestUser(Guid Id, string Username, string Email, string Password);

public static class TestUsers
{
    public const string Password = "Secret123!";

    public static string NewUsername() => $"u{Guid.NewGuid():N}"[..20];

    public static async Task<TestUser> RegisterAsync(HttpClient client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        var username = NewUsername();
        var email = $"{username}@example.com";

        using var response = await client.PostAsJsonAsync(
            "/api/users/register",
            new { username, email, password = Password },
            cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RegisterBody>(cancellationToken)
            ?? throw new InvalidOperationException("Register returned no body.");

        return new TestUser(body.Id, username, email, Password);
    }

    public static async Task<TestSession> LoginAsync(HttpClient client, TestUser user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        using var response = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await AuthApi.ReadSessionAsync(response, cancellationToken);
    }

    public static async Task<TestUser> RegisterAndLoginAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var user = await RegisterAsync(client, cancellationToken);
        var session = await LoginAsync(client, user, cancellationToken);

        AuthApi.UseAccessToken(client, session.AccessToken);
        return user;
    }
}
