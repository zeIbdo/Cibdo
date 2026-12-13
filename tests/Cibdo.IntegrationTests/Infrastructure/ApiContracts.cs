namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record TokenBody(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record WalletBody(Guid Id, string Status, IReadOnlyList<AccountBody> Accounts);

public sealed record AccountBody(Guid Id, string Currency, long Balance);
