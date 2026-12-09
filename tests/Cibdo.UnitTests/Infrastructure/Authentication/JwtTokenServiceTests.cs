using System.Security.Cryptography;

using Cibdo.Domain.Users;
using Cibdo.Infrastructure.Authentication;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public sealed class JwtTokenServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly JwtOptions _options = JwtTestKeys.ValidOptions(keyId: "cibdo-test-key");
    private readonly JwtSigningKeys _signingKeys;
    private readonly JwtTokenService _service;
    private readonly User _user = User.Create("ali", "ali@mail.com", "AQAAAAIAAYagAAAAEhashed-value", Guid.CreateVersion7()).Value;

    public JwtTokenServiceTests()
    {
        _signingKeys = new JwtSigningKeys(Options.Create(_options));
        _service = new JwtTokenService(Options.Create(_options), _signingKeys, new FixedTimeProvider(Now));
    }

    public void Dispose() => _signingKeys.Dispose();

    [Fact]
    public void CreateAccessToken_ContainsKidAndUserClaims()
    {
        var token = new JsonWebToken(_service.CreateAccessToken(_user).Token);

        Assert.Equal("cibdo-test-key", token.Kid);
        Assert.Equal("RS256", token.Alg);
        Assert.Equal(_user.Id.ToString(), token.Subject);
        Assert.Equal("ali", token.GetClaim(JwtRegisteredClaimNames.UniqueName).Value);
        Assert.Equal("User", token.GetClaim(JwtTokenService.RoleClaim).Value);
        Assert.Equal("cibdo", token.Issuer);
        Assert.Contains("cibdo-api", token.Audiences);
        Assert.False(string.IsNullOrEmpty(token.Id));
    }

    [Fact]
    public void CreateAccessToken_DoesNotContainEmailOrPhone()
    {
        var token = new JsonWebToken(_service.CreateAccessToken(_user).Token);

        Assert.False(token.TryGetClaim(JwtRegisteredClaimNames.Email, out _));
        Assert.DoesNotContain("ali@mail.com", token.EncodedPayload, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateAccessToken_ExpiresAfterConfiguredLifetime()
    {
        var accessToken = _service.CreateAccessToken(_user);
        var token = new JsonWebToken(accessToken.Token);

        Assert.Equal(Now + TimeSpan.FromMinutes(15), accessToken.ExpiresAt);
        Assert.Equal((Now + TimeSpan.FromMinutes(15)).UtcDateTime, token.ValidTo);
        Assert.Equal(Now.UtcDateTime, token.IssuedAt);
    }

    [Fact]
    public async Task CreateAccessToken_SignatureVerifiesWithPublicKeyOnly()
    {
        var token = _service.CreateAccessToken(_user).Token;
        var publicKey = new RsaSecurityKey(_signingKeys.Active.Rsa.ExportParameters(includePrivateParameters: false))
        {
            KeyId = "cibdo-test-key"
        };

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, ValidationParameters(publicKey));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task CreateAccessToken_DoesNotVerifyWithADifferentKey()
    {
        var token = _service.CreateAccessToken(_user).Token;
        using var otherRsa = RSA.Create(2048);
        var otherKey = new RsaSecurityKey(otherRsa.ExportParameters(includePrivateParameters: false))
        {
            KeyId = "cibdo-test-key"
        };

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, ValidationParameters(otherKey));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateRefreshToken_ReturnsDifferentTokenEachTime()
    {
        var first = _service.CreateRefreshToken();
        var second = _service.CreateRefreshToken();

        Assert.NotEqual(first.Token, second.Token);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void CreateRefreshToken_HashIsSha256OfToken()
    {
        var refreshToken = _service.CreateRefreshToken();

        Assert.Equal(_service.HashRefreshToken(refreshToken.Token), refreshToken.Hash);
        Assert.Equal(64, refreshToken.Hash.Length);
        Assert.NotEqual(refreshToken.Token, refreshToken.Hash);
    }

    [Fact]
    public void HashRefreshToken_SameInput_SameHash()
    {
        Assert.Equal(_service.HashRefreshToken("abc"), _service.HashRefreshToken("abc"));
        Assert.NotEqual(_service.HashRefreshToken("abc"), _service.HashRefreshToken("abd"));
    }

    private TokenValidationParameters ValidationParameters(SecurityKey key) => new()
    {
        ValidIssuer = _options.Issuer,
        ValidAudience = _options.Audience,
        IssuerSigningKey = key,
        ValidateLifetime = false
    };

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
