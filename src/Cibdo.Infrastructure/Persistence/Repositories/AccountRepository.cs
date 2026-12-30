using Cibdo.Domain.Accounts;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AccountRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(Guid walletId, string currency, CancellationToken cancellationToken = default) =>
        _dbContext.Accounts.AnyAsync(a => a.WalletId == walletId && a.Currency == currency, cancellationToken);

    public Task<Guid?> GetIdAsync(Guid walletId, string currency, CancellationToken cancellationToken = default) =>
        _dbContext.Accounts
            .Where(a => a.WalletId == walletId && a.Currency == currency)
            .Select(a => (Guid?)a.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Guid?> GetCashAccountIdAsync(string currency, CancellationToken cancellationToken = default) =>
        GetSystemAccountIdAsync($"cash-{currency}", cancellationToken);

    public Task<Guid?> GetFraudLossAccountIdAsync(string currency, CancellationToken cancellationToken = default) =>
        GetSystemAccountIdAsync($"fraud-loss-{currency}", cancellationToken);

    public Task AddIfMissingAsync(Account account, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);

        return _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO accounts (id, created_at, updated_at, wallet_id, code, currency, normal_balance, balance)
            VALUES ({account.Id}, {now}, NULL, {account.WalletId}, NULL, {account.Currency}, {account.NormalBalance.ToString()}, {account.Balance})
            ON CONFLICT (wallet_id, currency) DO NOTHING
            """,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Account>> LockAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(accountIds);

        var ids = accountIds.ToArray();

        return await _dbContext.Accounts
            .FromSql($"SELECT * FROM accounts WHERE id = ANY({ids}) ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }

    private Task<Guid?> GetSystemAccountIdAsync(string code, CancellationToken cancellationToken) =>
        _dbContext.Accounts
            .Where(a => a.Code == code)
            .Select(a => (Guid?)a.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Account account) => _dbContext.Accounts.Add(account);
}
