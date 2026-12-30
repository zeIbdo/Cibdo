using Cibdo.Domain.Wallets;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository : IWalletRepository
{
    private readonly ApplicationDbContext _dbContext;

    public WalletRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Wallet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Wallets.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<Wallet?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, cancellationToken);

    public void Add(Wallet wallet) => _dbContext.Wallets.Add(wallet);
}
