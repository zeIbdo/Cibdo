namespace Cibdo.Application.Transactions;

public sealed record TransactionHistoryItem(
    Guid Id,
    string Type,
    string Direction,
    long Amount,
    string Currency,
    string? Counterparty,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);
