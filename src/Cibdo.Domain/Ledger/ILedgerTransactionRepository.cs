namespace Cibdo.Domain.Ledger;

public interface ILedgerTransactionRepository
{
    Task<LedgerTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<LedgerTransaction?> GetByIdempotencyKeyAsync(Guid initiatedBy, string idempotencyKey, CancellationToken cancellationToken = default);

    Task<long> SumOutgoingSinceAsync(Guid initiatedBy, string currency, DateTimeOffset since, CancellationToken cancellationToken = default);

    void Add(LedgerTransaction transaction);
}
