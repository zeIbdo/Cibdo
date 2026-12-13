using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record TestUser(string Username, string Email, string Password, string AccessToken);

public static class TestUsers
{
    public const string Password = "Secret123!";

    public static string NewUsername() => $"u{Guid.NewGuid():N}"[..20];

    public static async Task<TestUser> RegisterAndLoginAsync(HttpClient client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        var username = NewUsername();
        var email = $"{username}@example.com";

        using var registerResponse = await client.PostAsJsonAsync(
            "/api/users/register",
            new { username, email, password = Password },
            cancellationToken);
        registerResponse.EnsureSuccessStatusCode();

        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { login = username, password = Password },
            cancellationToken);
        loginResponse.EnsureSuccessStatusCode();

        var tokens = await loginResponse.Content.ReadFromJsonAsync<TokenBody>(cancellationToken)
            ?? throw new InvalidOperationException("Login returned no body.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        return new TestUser(username, email, Password, tokens.AccessToken);
    }
}
