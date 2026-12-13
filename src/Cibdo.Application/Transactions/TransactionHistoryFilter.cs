using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

namespace Cibdo.Application.Transactions;

public sealed record TransactionHistoryFilter(
    Guid UserId,
    string? Currency,
    EntryDirection? Direction,
    TransactionType? Type,
    DateTimeOffset? From,
    DateTimeOffset? To,
    HistoryCursor? After,
    int Take);
