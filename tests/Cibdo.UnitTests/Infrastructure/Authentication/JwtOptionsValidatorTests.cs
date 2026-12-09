using Cibdo.Infrastructure.Authentication;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class JwtOptionsValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly JwtOptionsValidator _validator = new(new FixedTimeProvider(Now));

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        var result = _validator.Validate(null, JwtTestKeys.ValidOptions());

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_NoKeys_FailsWithGenerateHint()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7)
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("GenerateSigningKey", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_NoKeyActiveYet_Fails()
    {
        var options = WithKey(JwtTestKeys.NewPrivateKey(), activatesAt: Now.AddHours(1));

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_OneActiveAndOnePendingKey_Succeeds()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
            JwksCacheDuration = TimeSpan.FromHours(1),
            Keys =
            [
                new JwtSigningKeyOptions { Id = "current", PrivateKey = JwtTestKeys.NewPrivateKey() },
                new JwtSigningKeyOptions { Id = "next", PrivateKey = JwtTestKeys.NewPrivateKey(), ActivatesAt = Now.AddHours(1) }
            ]
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_DuplicateKeyIds_Fails()
    {
        var options = new JwtOptions
        {
            Issuer = "cibdo",
            Audience = "cibdo-api",
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
            JwksCacheDuration = TimeSpan.FromHours(1),
            Keys =
            [
                new JwtSigningKeyOptions { Id = "same", PrivateKey = JwtTestKeys.NewPrivateKey() },
                new JwtSigningKeyOptions { Id = "same", PrivateKey = JwtTestKeys.NewPrivateKey() }
            ]
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("not base64 at all")]
    [InlineData("aGVsbG8=")]
    public void Validate_InvalidPrivateKey_Fails(string privateKey)
    {
        var result = _validator.Validate(null, WithKey(privateKey));

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_KeySmallerThan2048Bits_Fails()
    {
        var result = _validator.Validate(null, WithKey(JwtTestKeys.NewPrivateKey(keySizeInBits: 1024)));

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_NonPositiveJwksCacheDuration_Fails()
    {
        var valid = JwtTestKeys.ValidOptions();
        var options = new JwtOptions
        {
            Issuer = valid.Issuer,
            Audience = valid.Audience,
            AccessTokenLifetime = valid.AccessTokenLifetime,
            RefreshTokenLifetime = valid.RefreshTokenLifetime,
            JwksCacheDuration = TimeSpan.Zero,
            Keys = valid.Keys
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_NonPositiveLifetime_Fails()
    {
        var valid = JwtTestKeys.ValidOptions();
        var options = new JwtOptions
        {
            Issuer = valid.Issuer,
            Audience = valid.Audience,
            AccessTokenLifetime = TimeSpan.Zero,
            RefreshTokenLifetime = valid.RefreshTokenLifetime,
            JwksCacheDuration = valid.JwksCacheDuration,
            Keys = valid.Keys
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    private static JwtOptions WithKey(string privateKey, DateTimeOffset? activatesAt = null) => new()
    {
        Issuer = "cibdo",
        Audience = "cibdo-api",
        AccessTokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7),
        JwksCacheDuration = TimeSpan.FromHours(1),
        Keys = [new JwtSigningKeyOptions { Id = "test-key", PrivateKey = privateKey, ActivatesAt = activatesAt }]
    };
}
