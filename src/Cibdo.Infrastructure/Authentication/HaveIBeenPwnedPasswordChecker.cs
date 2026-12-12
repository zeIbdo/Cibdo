using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Cibdo.Application.Abstractions.Authentication;

using Microsoft.Extensions.Logging;

namespace Cibdo.Infrastructure.Authentication;

public sealed partial class HaveIBeenPwnedPasswordChecker : IPwnedPasswordChecker
{
    public static readonly Uri BaseAddress = new("https://api.pwnedpasswords.com/");
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private const int PrefixLength = 5;
    private const string UserAgent = "Cibdo";

    private readonly HttpClient _httpClient;
    private readonly ILogger<HaveIBeenPwnedPasswordChecker> _logger;

    public HaveIBeenPwnedPasswordChecker(HttpClient httpClient, ILogger<HaveIBeenPwnedPasswordChecker> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> IsPwnedAsync(string password, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(password);

        var hash = Sha1Hex(password);
        var prefix = hash[..PrefixLength];
        var suffix = hash[PrefixLength..];

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"range/{prefix}", UriKind.Relative));
            request.Headers.UserAgent.ParseAdd(UserAgent);
            request.Headers.Add("Add-Padding", "true");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return ContainsBreachedSuffix(body, suffix);
        }
        catch (HttpRequestException exception)
        {
            LogCheckSkipped(_logger, exception);
            return false;
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogCheckSkipped(_logger, exception);
            return false;
        }
    }

    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms", Justification = "SHA-1 is the lookup key the Pwned Passwords API requires; it is not used to store or protect passwords.")]
    private static string Sha1Hex(string password) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));

    private static bool ContainsBreachedSuffix(string body, string suffix)
    {
        foreach (var line in body.AsSpan().EnumerateLines())
        {
            var separator = line.IndexOf(':');
            if (separator < 0 || !line[..separator].Equals(suffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return long.TryParse(line[(separator + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                && count > 0;
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Pwned Passwords check skipped because the service could not be reached; the password was accepted.")]
    private static partial void LogCheckSkipped(ILogger logger, Exception exception);
}
