using Cibdo.Infrastructure.Authentication;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class IdentityPasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("Secret123!");

        Assert.True(_hasher.Verify("Secret123!", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("Secret123!");

        Assert.False(_hasher.Verify("Secret123?", hash));
    }

    [Fact]
    public void Verify_NoHash_ReturnsFalse()
    {
        Assert.False(_hasher.Verify("Secret123!", passwordHash: null));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("Secret123!"), _hasher.Hash("Secret123!"));
    }
}
