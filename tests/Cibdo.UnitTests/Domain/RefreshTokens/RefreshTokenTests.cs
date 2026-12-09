using Cibdo.Domain.RefreshTokens;

namespace Cibdo.UnitTests.Domain.RefreshTokens;

public class RefreshTokenTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private static RefreshToken CreateToken() => RefreshToken.Create(UserId, "hash-1", Now, Lifetime).Value;

    [Fact]
    public void Create_ValidInput_ReturnsActiveTokenInNewFamily()
    {
        var result = RefreshToken.Create(UserId, "hash-1", Now, Lifetime);

        Assert.True(result.IsSuccess);
        var token = result.Value;
        Assert.Equal(UserId, token.UserId);
        Assert.Equal("hash-1", token.TokenHash);
        Assert.NotEqual(Guid.Empty, token.FamilyId);
        Assert.Equal(Now + Lifetime, token.ExpiresAt);
        Assert.True(token.IsActive(Now));
    }

    [Fact]
    public void Create_TwoLogins_GetDifferentFamilies()
    {
        var first = CreateToken();
        var second = CreateToken();

        Assert.NotEqual(first.FamilyId, second.FamilyId);
    }

    [Fact]
    public void Create_EmptyUser_ReturnsInvalidUser()
    {
        var result = RefreshToken.Create(Guid.Empty, "hash-1", Now, Lifetime);

        Assert.Equal(RefreshTokenErrors.InvalidUser, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyHash_ReturnsInvalidTokenHash(string tokenHash)
    {
        var result = RefreshToken.Create(UserId, tokenHash, Now, Lifetime);

        Assert.Equal(RefreshTokenErrors.InvalidTokenHash, result.Error);
    }

    [Fact]
    public void Create_NonPositiveLifetime_ReturnsInvalidLifetime()
    {
        var result = RefreshToken.Create(UserId, "hash-1", Now, TimeSpan.Zero);

        Assert.Equal(RefreshTokenErrors.InvalidLifetime, result.Error);
    }

    [Fact]
    public void IsActive_AtExpiry_ReturnsFalse()
    {
        var token = CreateToken();

        Assert.False(token.IsActive(Now + Lifetime));
    }

    [Fact]
    public void Rotate_ActiveToken_MarksItUsedAndReturnsSuccessorInSameFamily()
    {
        var token = CreateToken();
        var later = Now.AddMinutes(20);

        var result = token.Rotate("hash-2", later, Lifetime);

        Assert.True(result.IsSuccess);
        Assert.Equal(later, token.UsedAt);
        Assert.False(token.IsActive(later));

        var successor = result.Value;
        Assert.NotEqual(token.Id, successor.Id);
        Assert.Equal(successor.Id, token.ReplacedByTokenId);
        Assert.Equal(token.FamilyId, successor.FamilyId);
        Assert.Equal(token.UserId, successor.UserId);
        Assert.Equal("hash-2", successor.TokenHash);
        Assert.True(successor.IsActive(later));
    }

    [Fact]
    public void Rotate_AlreadyUsedToken_ReturnsNotActive()
    {
        var token = CreateToken();
        token.Rotate("hash-2", Now, Lifetime);

        var result = token.Rotate("hash-3", Now, Lifetime);

        Assert.Equal(RefreshTokenErrors.NotActive, result.Error);
    }

    [Fact]
    public void Rotate_ExpiredToken_ReturnsNotActive()
    {
        var token = CreateToken();

        var result = token.Rotate("hash-2", Now + Lifetime, Lifetime);

        Assert.Equal(RefreshTokenErrors.NotActive, result.Error);
        Assert.Null(token.UsedAt);
    }

    [Fact]
    public void Rotate_InvalidNewHash_LeavesTokenUnused()
    {
        var token = CreateToken();

        var result = token.Rotate(" ", Now, Lifetime);

        Assert.Equal(RefreshTokenErrors.InvalidTokenHash, result.Error);
        Assert.Null(token.UsedAt);
        Assert.Null(token.ReplacedByTokenId);
        Assert.True(token.IsActive(Now));
    }

    [Fact]
    public void Revoke_ActiveToken_MakesItInactive()
    {
        var token = CreateToken();

        token.Revoke(Now);

        Assert.Equal(Now, token.RevokedAt);
        Assert.False(token.IsActive(Now));
    }

    [Fact]
    public void Revoke_Twice_KeepsFirstRevocationTime()
    {
        var token = CreateToken();

        token.Revoke(Now);
        token.Revoke(Now.AddHours(1));

        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public void Rotate_RevokedToken_ReturnsNotActive()
    {
        var token = CreateToken();
        token.Revoke(Now);

        var result = token.Rotate("hash-2", Now, Lifetime);

        Assert.Equal(RefreshTokenErrors.NotActive, result.Error);
    }

    [Fact]
    public void IsWithinReuseGracePeriod_UnusedToken_ReturnsFalse()
    {
        var token = CreateToken();

        Assert.False(token.IsWithinReuseGracePeriod(Now));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(29, true)]
    [InlineData(30, false)]
    [InlineData(600, false)]
    public void IsWithinReuseGracePeriod_UsedToken_DependsOnTimeSinceUse(int secondsSinceUse, bool expected)
    {
        var token = CreateToken();
        token.Rotate("hash-2", Now, Lifetime);

        Assert.Equal(expected, token.IsWithinReuseGracePeriod(Now.AddSeconds(secondsSinceUse)));
    }
}
