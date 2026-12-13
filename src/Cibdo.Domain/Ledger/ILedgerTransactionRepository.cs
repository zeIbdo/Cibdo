namespace Cibdo.Domain.Ledger;

public interface ILedgerTransactionRepository
{
    Task<LedgerTransaction?> GetByIdempotencyKeyAsync(Guid initiatedBy, string idempotencyKey, CancellationToken cancellationToken = default);

    Task<long> SumTransfersSinceAsync(Guid initiatedBy, string currency, DateTimeOffset since, CancellationToken cancellationToken = default);

    void Add(LedgerTransaction transaction);
}
