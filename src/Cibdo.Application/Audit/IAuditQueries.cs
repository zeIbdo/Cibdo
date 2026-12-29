using Cibdo.Application.Transactions;

namespace Cibdo.Application.Audit;

public interface IAuditQueries
{
    Task<IReadOnlyList<AuditEntryResponse>> GetForUserAsync(
        Guid targetUserId,
        HistoryCursor? after,
        int take,
        CancellationToken cancellationToken = default);
}
