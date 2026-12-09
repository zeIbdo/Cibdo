namespace Cibdo.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public TimeSpan AccessTokenLifetime { get; init; }

    public TimeSpan RefreshTokenLifetime { get; init; }

    public TimeSpan JwksCacheDuration { get; init; }

    public IReadOnlyList<JwtSigningKeyOptions> Keys { get; init; } = [];
}

public sealed class JwtSigningKeyOptions
{
    public string Id { get; init; } = string.Empty;

    public string PrivateKey { get; init; } = string.Empty;

    public DateTimeOffset? ActivatesAt { get; init; }
}
