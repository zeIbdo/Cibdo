using Cibdo.Domain.Wallets;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository : IWalletRepository
{
    private readonly ApplicationDbContext _dbContext;

    public WalletRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Wallet wallet) => _dbContext.Wallets.Add(wallet);
}
