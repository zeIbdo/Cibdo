namespace Cibdo.Application.Transactions;

public sealed record TransactionHistoryRow(HistoryCursor Cursor, TransactionHistoryItem Item);
