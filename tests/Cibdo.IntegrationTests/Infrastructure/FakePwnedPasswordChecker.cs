using Cibdo.Application.Abstractions.Authentication;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed class FakePwnedPasswordChecker : IPwnedPasswordChecker
{
    public const string PwnedPassword = "Password1!";

    public const string PwnedMessage = "This password has appeared in a data breach. Choose a different one.";

    public Task<bool> IsPwnedAsync(string password, CancellationToken cancellationToken = default) =>
        Task.FromResult(password == PwnedPassword);
}
