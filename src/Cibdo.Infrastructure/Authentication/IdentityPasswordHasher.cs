using Cibdo.Application.Abstractions.Authentication;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Authentication;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private const int IterationCount = 210_000;

    private readonly PasswordHasher<object> _hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = IterationCount }));

    private readonly Lazy<string> _dummyHash;

    public IdentityPasswordHasher()
    {
        _dummyHash = new Lazy<string>(() => Hash(Guid.NewGuid().ToString()));
    }

    public string Hash(string password) => _hasher.HashPassword(user: null!, password);

    public bool Verify(string password, string? passwordHash)
    {
        var matches = _hasher.VerifyHashedPassword(user: null!, passwordHash ?? _dummyHash.Value, password)
            != PasswordVerificationResult.Failed;

        return passwordHash is not null && matches;
    }
}
