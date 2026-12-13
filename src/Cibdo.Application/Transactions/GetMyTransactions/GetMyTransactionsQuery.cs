using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Transactions.GetMyTransactions;

public sealed record GetMyTransactionsQuery(
    Guid UserId,
    string? Currency,
    string? Direction,
    string? Type,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? Limit,
    string? Cursor) : IQuery<Result<TransactionPage>>;
