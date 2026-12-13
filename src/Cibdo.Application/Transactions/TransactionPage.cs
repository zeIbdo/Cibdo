namespace Cibdo.Application.Transactions;

public sealed record TransactionPage(IReadOnlyList<TransactionHistoryItem> Items, string? NextCursor);
