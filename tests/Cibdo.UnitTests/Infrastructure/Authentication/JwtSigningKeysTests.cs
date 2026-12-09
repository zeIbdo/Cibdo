using System.Buffers.Text;
using System.Text.Json;

using Cibdo.Infrastructure.Authentication;

using Microsoft.Extensions.Options;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class JwtSigningKeysTests
{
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
    public void PublicKeys_DescribeTheActiveKey()
    {
        using var signingKeys = new JwtSigningKeys(Options.Create(JwtTestKeys.ValidOptions(keyId: "cibdo-test-key")));

        var publicKey = Assert.Single(signingKeys.PublicKeys);
        var expected = signingKeys.Active.Rsa.ExportParameters(includePrivateParameters: false);

        Assert.Equal("cibdo-test-key", publicKey.Kid);
        Assert.Equal("RSA", publicKey.Kty);
        Assert.Equal("RS256", publicKey.Alg);
        Assert.Equal("sig", publicKey.Use);
        Assert.Equal(expected.Modulus, Base64Url.DecodeFromChars(publicKey.N));
        Assert.Equal(expected.Exponent, Base64Url.DecodeFromChars(publicKey.E));
    }

    [Fact]
    public void Rotation_PublishesEveryKeyButSignsWithTheActiveOne()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
            ActiveKeyId = "new-key",
            Keys =
            [
                new JwtSigningKeyOptions { Id = "old-key", PrivateKey = JwtTestKeys.NewPrivateKey() },
                new JwtSigningKeyOptions { Id = "new-key", PrivateKey = JwtTestKeys.NewPrivateKey() }
            ]
        };

        using var signingKeys = new JwtSigningKeys(Options.Create(options));

        string[] expectedKeyIds = ["old-key", "new-key"];
        Assert.Equal(expectedKeyIds, signingKeys.PublicKeys.Select(k => k.Kid));
        Assert.Equal("new-key", signingKeys.Active.KeyId);
        Assert.Equal("new-key", signingKeys.SigningCredentials.Key.KeyId);
    }
}
