using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class JwksTests
{
    private readonly ApiFixture _api;

    public JwksTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Jwks_ReturnsCacheablePublicSigningKey()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.GetAsync("/.well-known/jwks.json", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromHours(1), response.Headers.CacheControl?.MaxAge);
        var jwks = await response.Content.ReadFromJsonAsync<JsonWebKeySetBody>(cancellationToken);
        Assert.NotNull(jwks);
        var key = Assert.Single(jwks.Keys);
        Assert.Equal(TestSigningKey.Id, key.Kid);
        Assert.Equal("RSA", key.Kty);
        Assert.Equal("sig", key.Use);
        Assert.Equal("RS256", key.Alg);
    }

    [Fact]
    public async Task Jwks_PublicKey_VerifiesAccessTokenSignature()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var session = await TestUsers.LoginAsync(client, user, cancellationToken);

        var jwks = await client.GetFromJsonAsync<JsonWebKeySetBody>("/.well-known/jwks.json", cancellationToken);

        Assert.NotNull(jwks);
        var key = Assert.Single(jwks.Keys);
        using var rsa = RSA.Create(new RSAParameters
        {
            Modulus = Base64Url.DecodeFromChars(key.N),
            Exponent = Base64Url.DecodeFromChars(key.E)
        });
        var parts = JwtParts.Split(session.AccessToken);
        var signedData = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        var signature = Base64Url.DecodeFromChars(parts[2]);
        Assert.True(rsa.VerifyData(signedData, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }
}
