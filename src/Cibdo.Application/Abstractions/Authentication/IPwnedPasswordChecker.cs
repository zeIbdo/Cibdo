namespace Cibdo.Application.Abstractions.Authentication;

public interface IPwnedPasswordChecker
{
    Task<bool> IsPwnedAsync(string password, CancellationToken cancellationToken = default);
}
