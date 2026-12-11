using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Infrastructure.Authentication;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public class IdentityPasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Verify_CorrectPassword_ReturnsSuccess()
    {
        var hash = _hasher.Hash("Secret123!");

        Assert.Equal(PasswordVerification.Success, _hasher.Verify("Secret123!", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFailed()
    {
        var hash = _hasher.Hash("Secret123!");

        Assert.Equal(PasswordVerification.Failed, _hasher.Verify("Secret123?", hash));
    }

    [Fact]
    public void Verify_NoHash_ReturnsFailed()
    {
        Assert.Equal(PasswordVerification.Failed, _hasher.Verify("Secret123!", passwordHash: null));
    }

    [Fact]
    public void Verify_HashWithFewerIterations_ReturnsSuccessRehashNeeded()
    {
        var olderHasher = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 100_000 }));
        var olderHash = olderHasher.HashPassword(user: null!, "Secret123!");

        Assert.Equal(PasswordVerification.SuccessRehashNeeded, _hasher.Verify("Secret123!", olderHash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("Secret123!"), _hasher.Hash("Secret123!"));
    }
}
