using Cibdo.Application.Transactions;
using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Audit.GetUserAudit;

public sealed class GetUserAuditQueryHandler : IQueryHandler<GetUserAuditQuery, Result<AuditPage>>
{
    public const int DefaultLimit = 20;

    private readonly IAuditQueries _auditQueries;

    public GetUserAuditQueryHandler(IAuditQueries auditQueries)
    {
        _auditQueries = auditQueries;
    }

    public async ValueTask<Result<AuditPage>> Handle(GetUserAuditQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var limit = query.Limit ?? DefaultLimit;
        HistoryCursor? after = HistoryCursor.TryDecode(query.Cursor, out var cursor) ? cursor : null;

        var entries = await _auditQueries.GetForUserAsync(query.UserId, after, limit + 1, cancellationToken);

        var page = entries.Take(limit).ToList();
        var nextCursor = entries.Count > limit ? new HistoryCursor(page[^1].CreatedAt, page[^1].Id).Encode() : null;

        return new AuditPage(page, nextCursor);
    }
}
