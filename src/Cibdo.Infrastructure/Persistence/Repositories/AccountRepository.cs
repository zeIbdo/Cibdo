using Cibdo.Domain.Accounts;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AccountRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Account account) => _dbContext.Accounts.Add(account);
}
