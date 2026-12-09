using Cibdo.Infrastructure.Authentication;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class JwtOptionsValidatorTests
{
    private readonly JwtOptionsValidator _validator = new();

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
    public void Validate_ActiveKeyIdNotInKeys_Fails()
    {
        var valid = JwtTestKeys.ValidOptions();
        var options = new JwtOptions
        {
            Issuer = valid.Issuer,
            Audience = valid.Audience,
            AccessTokenLifetime = valid.AccessTokenLifetime,
            RefreshTokenLifetime = valid.RefreshTokenLifetime,
            ActiveKeyId = "missing-key",
            Keys = valid.Keys
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("not base64 at all")]
    [InlineData("aGVsbG8=")]
    public void Validate_InvalidPrivateKey_Fails(string privateKey)
    {
        var options = WithKey(privateKey);

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_KeySmallerThan2048Bits_Fails()
    {
        var options = WithKey(JwtTestKeys.NewPrivateKey(keySizeInBits: 1024));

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
            ActiveKeyId = valid.ActiveKeyId,
            Keys = valid.Keys
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    private static JwtOptions WithKey(string privateKey) => new()
    {
        Issuer = "cibdo",
        Audience = "cibdo-api",
        AccessTokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7),
        ActiveKeyId = "test-key",
        Keys = [new JwtSigningKeyOptions { Id = "test-key", PrivateKey = privateKey }]
    };
}
