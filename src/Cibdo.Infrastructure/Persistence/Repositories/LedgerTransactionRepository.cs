using Cibdo.Domain.Ledger;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class LedgerTransactionRepository : ILedgerTransactionRepository
{
    private readonly ApplicationDbContext _dbContext;

    public LedgerTransactionRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<LedgerTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.LedgerTransactions
            .Include(t => t.Entries)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<LedgerTransaction?> GetByIdempotencyKeyAsync(
        Guid initiatedBy,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _dbContext.LedgerTransactions
            .Include(t => t.Entries)
            .FirstOrDefaultAsync(t => t.InitiatedBy == initiatedBy && t.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<long> SumOutgoingSinceAsync(
        Guid initiatedBy,
        string currency,
        DateTimeOffset since,
        CancellationToken cancellationToken = default) =>
        _dbContext.LedgerTransactions
            .Where(t => t.InitiatedBy == initiatedBy
                && (t.Type == TransactionType.Transfer || t.Type == TransactionType.Withdrawal)
                && (t.Status == TransactionStatus.Completed || t.Status == TransactionStatus.Pending)
                && t.Currency == currency
                && t.CreatedAt > since)
            .SumAsync(t => t.Amount, cancellationToken);

    public void Add(LedgerTransaction transaction) => _dbContext.LedgerTransactions.Add(transaction);
}
