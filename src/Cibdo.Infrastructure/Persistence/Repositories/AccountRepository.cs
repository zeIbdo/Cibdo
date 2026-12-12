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

    public void Add(Account account) => _dbContext.Accounts.Add(account);
}
