using System.Security.Cryptography;

using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Authentication;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public const int MinimumKeySizeInBits = 2048;

    private readonly TimeProvider _timeProvider;

    public JwtOptionsValidator(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (options.AccessTokenLifetime <= TimeSpan.Zero)
        {
            failures.Add("Jwt:AccessTokenLifetime must be positive.");
        }

        if (options.RefreshTokenLifetime <= TimeSpan.Zero)
        {
            failures.Add("Jwt:RefreshTokenLifetime must be positive.");
        }

        if (options.JwksCacheDuration <= TimeSpan.Zero)
        {
            failures.Add("Jwt:JwksCacheDuration must be positive.");
        }

        if (options.Keys.Count == 0)
        {
            failures.Add("Jwt:Keys is empty. Generate a key with: dotnet run tools/GenerateSigningKey.cs");
            return ValidateOptionsResult.Fail(failures);
        }

        foreach (var key in options.Keys)
        {
            if (string.IsNullOrWhiteSpace(key.Id))
            {
                failures.Add("Every key in Jwt:Keys needs an Id.");
            }
            else if (!IsValidPrivateKey(key.PrivateKey))
            {
                failures.Add($"Jwt key '{key.Id}' is not a valid RSA private key of at least {MinimumKeySizeInBits} bits.");
            }
        }

        if (options.Keys.Select(k => k.Id).Distinct(StringComparer.Ordinal).Count() != options.Keys.Count)
        {
            failures.Add("Key IDs in Jwt:Keys must be unique.");
        }

        var now = _timeProvider.GetUtcNow();
        if (!options.Keys.Any(k => (k.ActivatesAt ?? DateTimeOffset.MinValue) <= now))
        {
            failures.Add("No key in Jwt:Keys is active yet, so nothing can sign tokens. At least one key needs an ActivatesAt in the past.");
        }

        return failures.Count > 0 ? ValidateOptionsResult.Fail(failures) : ValidateOptionsResult.Success;
    }

    private static bool IsValidPrivateKey(string privateKey)
    {
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKey), out _);
            return rsa.KeySize >= MinimumKeySizeInBits;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
