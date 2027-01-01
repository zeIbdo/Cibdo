namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record TokenBody(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record RegisterBody(Guid Id);

public sealed record CurrentUserBody(
    Guid Id,
    string Username,
    string Email,
    string? Phone,
    string Role,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record UserOverviewBody(
    Guid Id,
    string Username,
    string Email,
    string Role,
    string Status,
    string Tier,
    WalletBody? Wallet);

public sealed record AuditPageBody(IReadOnlyList<AuditEntryBody> Items, string? NextCursor);

public sealed record AuditEntryBody(
    Guid Id,
    string Admin,
    string Action,
    string Reason,
    string? Details,
    Guid? LedgerTransactionId,
    DateTimeOffset CreatedAt);

public sealed record ReverseTransferBody(Guid ReversalId, long Refunded, long TakenFromRecipient, long CoveredByCibdo);

public sealed record WalletBody(Guid Id, string Status, IReadOnlyList<AccountBody> Accounts);

public sealed record AccountBody(Guid Id, string Currency, long Balance);

public sealed record CurrencyBody(string Code, int DecimalPlaces);

public sealed record TransferBody(
    Guid Id,
    string Recipient,
    string Currency,
    long Amount,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record TransferDetailsBody(
    Guid Id,
    string Sender,
    string Recipient,
    string Currency,
    long Amount,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record PaymentBody(
    Guid Id,
    string Type,
    string Status,
    string Currency,
    long Amount,
    string? FailureCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);

public sealed record TransactionPageBody(IReadOnlyList<TransactionItemBody> Items, string? NextCursor);

public sealed record TransactionItemBody(
    Guid Id,
    string Type,
    string Direction,
    long Amount,
    string Currency,
    string? Counterparty,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record JsonWebKeySetBody(IReadOnlyList<JsonWebKeyBody> Keys);

public sealed record JsonWebKeyBody(string Kty, string Kid, string Use, string Alg, string N, string E);

public sealed record ProblemBody(
    int Status,
    string Title,
    string? Detail,
    string? Code,
    IReadOnlyDictionary<string, string[]>? Errors);
