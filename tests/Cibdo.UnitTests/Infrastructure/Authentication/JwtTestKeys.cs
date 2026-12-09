using System.Security.Cryptography;

using Cibdo.Infrastructure.Authentication;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

internal static class JwtTestKeys
{
    public static string NewPrivateKey(int keySizeInBits = 2048)
    {
        using var rsa = RSA.Create(keySizeInBits);
        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }

    public static JwtOptions ValidOptions(string keyId = "test-key") => new()
    {
        Issuer = "cibdo",
        Audience = "cibdo-api",
        AccessTokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7),
        JwksCacheDuration = TimeSpan.FromHours(1),
        Keys = [new JwtSigningKeyOptions { Id = keyId, PrivateKey = NewPrivateKey() }]
    };
}
