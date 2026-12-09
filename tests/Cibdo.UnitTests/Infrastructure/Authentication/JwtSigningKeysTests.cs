using System.Buffers.Text;
using System.Text.Json;

using Cibdo.Infrastructure.Authentication;

using Microsoft.Extensions.Options;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class JwtSigningKeysTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PublicKeys_ContainOnlyPublicFields()
    {
        using var signingKeys = new JwtSigningKeys(Options.Create(JwtTestKeys.ValidOptions()));

        var json = JsonSerializer.Serialize(signingKeys.PublicKeys[0], JsonSerializerOptions.Web);
        var fields = JsonDocument.Parse(json).RootElement.EnumerateObject().Select(p => p.Name).Order();

        string[] expectedFields = ["alg", "e", "kid", "kty", "n", "use"];
        Assert.Equal(expectedFields, fields);
    }

    [Fact]
    public void PublicKeys_DescribeTheConfiguredKey()
    {
        using var signingKeys = new JwtSigningKeys(Options.Create(JwtTestKeys.ValidOptions(keyId: "cibdo-test-key")));

        var publicKey = Assert.Single(signingKeys.PublicKeys);
        var expected = signingKeys.All[0].Rsa.ExportParameters(includePrivateParameters: false);

        Assert.Equal("cibdo-test-key", publicKey.Kid);
        Assert.Equal("RSA", publicKey.Kty);
        Assert.Equal("RS256", publicKey.Alg);
        Assert.Equal("sig", publicKey.Use);
        Assert.Equal(expected.Modulus, Base64Url.DecodeFromChars(publicKey.N));
        Assert.Equal(expected.Exponent, Base64Url.DecodeFromChars(publicKey.E));
    }

    [Fact]
    public void Rotation_PendingKeyIsPublishedButOnlySignsAfterActivation()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
            Keys =
            [
                new JwtSigningKeyOptions { Id = "old-key", PrivateKey = JwtTestKeys.NewPrivateKey() },
                new JwtSigningKeyOptions { Id = "new-key", PrivateKey = JwtTestKeys.NewPrivateKey(), ActivatesAt = Now.AddHours(1) }
            ]
        };

        using var signingKeys = new JwtSigningKeys(Options.Create(options));

        string[] expectedKeyIds = ["old-key", "new-key"];
        Assert.Equal(expectedKeyIds, signingKeys.PublicKeys.Select(k => k.Kid));
        Assert.Equal("old-key", signingKeys.GetSigningCredentials(Now).Key.KeyId);
        Assert.Equal("old-key", signingKeys.GetSigningCredentials(Now.AddMinutes(59)).Key.KeyId);
        Assert.Equal("new-key", signingKeys.GetSigningCredentials(Now.AddHours(1)).Key.KeyId);
    }

    [Fact]
    public void GetSigningCredentials_NoKeyActiveYet_Throws()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
            Keys = [new JwtSigningKeyOptions { Id = "future", PrivateKey = JwtTestKeys.NewPrivateKey(), ActivatesAt = Now.AddHours(1) }]
        };

        using var signingKeys = new JwtSigningKeys(Options.Create(options));

        Assert.Throws<InvalidOperationException>(() => signingKeys.GetSigningCredentials(Now));
    }
}
