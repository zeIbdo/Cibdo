using Cibdo.Application.Abstractions.Authentication;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Authentication;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private const int IterationCount = 210_000;

    private readonly PasswordHasher<object> _hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = IterationCount }));

    public string Hash(string password) => _hasher.HashPassword(user: null!, password);

    public bool Verify(string password, string passwordHash) =>
        _hasher.VerifyHashedPassword(user: null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
