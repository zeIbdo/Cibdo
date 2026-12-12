using Cibdo.Application.Wallets;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class WalletQueries : IWalletQueries
{
    private readonly ApplicationDbContext _dbContext;

    public WalletQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WalletResponse?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var wallet = await _dbContext.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => new
            {
                w.Id,
                w.Status,
                Accounts = _dbContext.Accounts
                    .Where(a => a.WalletId == w.Id)
                    .OrderBy(a => a.Currency)
                    .Select(a => new AccountResponse(a.Id, a.Currency, a.Balance))
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return wallet is null
            ? null
            : new WalletResponse(wallet.Id, wallet.Status.ToString(), wallet.Accounts);
    }
}
