using Cibdo.Application.Abstractions.Authentication;

namespace Cibdo.UnitTests;

internal sealed class FakePwnedPasswordChecker : IPwnedPasswordChecker
{
    private readonly HashSet<string> _pwnedPasswords;

    public FakePwnedPasswordChecker(params string[] pwnedPasswords)
    {
        _pwnedPasswords = new HashSet<string>(pwnedPasswords, StringComparer.Ordinal);
    }

    public int Calls { get; private set; }

    public Task<bool> IsPwnedAsync(string password, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(_pwnedPasswords.Contains(password));
    }
}
