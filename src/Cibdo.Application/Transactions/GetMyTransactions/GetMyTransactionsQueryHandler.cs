using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

using Mediator;

namespace Cibdo.Application.Transactions.GetMyTransactions;

public sealed class GetMyTransactionsQueryHandler : IQueryHandler<GetMyTransactionsQuery, Result<TransactionPage>>
{
    public const int DefaultLimit = 20;

    private readonly ITransactionQueries _transactionQueries;

    public GetMyTransactionsQueryHandler(ITransactionQueries transactionQueries)
    {
        _transactionQueries = transactionQueries;
    }

    public async ValueTask<Result<TransactionPage>> Handle(GetMyTransactionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var limit = query.Limit ?? DefaultLimit;
        string? currency = CurrencyCodeRules.TryNormalize(query.Currency, out var code) ? code : null;
        EntryDirection? direction = TransactionFilters.TryParseDirection(query.Direction, out var parsedDirection) ? parsedDirection : null;
        TransactionType? type = TransactionFilters.TryParseType(query.Type, out var parsedType) ? parsedType : null;
        HistoryCursor? after = HistoryCursor.TryDecode(query.Cursor, out var cursor) ? cursor : null;

        var filter = new TransactionHistoryFilter(
            query.UserId,
            currency,
            direction,
            type,
            query.From?.ToUniversalTime(),
            query.To?.ToUniversalTime(),
            after,
            limit + 1);
        var rows = await _transactionQueries.GetHistoryAsync(filter, cancellationToken);

        var page = rows.Take(limit).ToList();
        var nextCursor = rows.Count > limit ? page[^1].Cursor.Encode() : null;

        return new TransactionPage(page.Select(row => row.Item).ToList(), nextCursor);
    }
}
