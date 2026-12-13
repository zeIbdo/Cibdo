using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.Net.Http.Headers;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record TestSession(string AccessToken, string RefreshToken);

public static class AuthApi
{
    public const string RefreshCookieName = "__Secure-cibdo_refresh_token";

    public static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string login,
        string password,
        CancellationToken cancellationToken) =>
        PostAsync(client, "/api/auth/login", new { login, password }, refreshToken: null, cancellationToken);

    public static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string login,
        string password,
        string previousRefreshToken,
        CancellationToken cancellationToken) =>
        PostAsync(client, "/api/auth/login", new { login, password }, previousRefreshToken, cancellationToken);

    public static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken, CancellationToken cancellationToken) =>
        PostAsync(client, "/api/auth/refresh", body: null, refreshToken, cancellationToken);

    public static Task<HttpResponseMessage> LogoutAsync(HttpClient client, string refreshToken, CancellationToken cancellationToken) =>
        PostAsync(client, "/api/auth/logout", body: null, refreshToken, cancellationToken);

    public static Task<HttpResponseMessage> ChangePasswordAsync(
        HttpClient client,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken) =>
        PostAsync(client, "/api/auth/change-password", new { currentPassword, newPassword }, refreshToken: null, cancellationToken);

    public static void UseAccessToken(HttpClient client, string accessToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public static SetCookieHeaderValue? FindRefreshCookie(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (!response.Headers.TryGetValues(HeaderNames.SetCookie, out var setCookieHeaders))
        {
            return null;
        }

        return SetCookieHeaderValue.ParseList(setCookieHeaders.ToList())
            .SingleOrDefault(cookie => cookie.Name.Equals(RefreshCookieName, StringComparison.Ordinal));
    }

    public static async Task<TestSession> ReadSessionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        var body = await response.Content.ReadFromJsonAsync<TokenBody>(cancellationToken)
            ?? throw new InvalidOperationException("The response has no token body.");
        var cookie = FindRefreshCookie(response)
            ?? throw new InvalidOperationException("The response has no refresh token cookie.");

        return new TestSession(body.AccessToken, cookie.Value.ToString());
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        object? body,
        string? refreshToken,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, path);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (refreshToken is not null)
        {
            request.Headers.Add(HeaderNames.Cookie, $"{RefreshCookieName}={refreshToken}");
        }

        return await client.SendAsync(request, cancellationToken);
    }
}
