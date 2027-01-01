using Cibdo.Application.Audit;
using Cibdo.Application.Transactions;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class AuditQueries : IAuditQueries
{
    private readonly ApplicationDbContext _dbContext;

    public AuditQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AuditEntryResponse>> GetForUserAsync(
        Guid targetUserId,
        HistoryCursor? after,
        int take,
        CancellationToken cancellationToken = default)
    {
        var entries = _dbContext.AuditEntries
            .AsNoTracking()
            .Where(entry => entry.TargetUserId == targetUserId);

        if (after is { } cursor)
        {
            entries = entries.Where(entry => EF.Functions.LessThan(
                ValueTuple.Create(entry.CreatedAt, entry.Id),
                ValueTuple.Create(cursor.CreatedAt, cursor.EntryId)));
        }

        var rows = await (
            from entry in entries
            join admin in _dbContext.Users on entry.AdminId equals admin.Id
            orderby entry.CreatedAt descending, entry.Id descending
            select new { entry.Id, Admin = admin.Username, entry.Action, entry.Reason, entry.Details, entry.LedgerTransactionId, entry.CreatedAt })
            .Take(take)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new AuditEntryResponse(
                row.Id,
                row.Admin,
                row.Action.ToString(),
                row.Reason,
                row.Details,
                row.LedgerTransactionId,
                row.CreatedAt))
            .ToList();
    }
}
