using Cibdo.Domain.Currencies;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class CurrencyRepository : ICurrencyRepository
{
    private readonly ApplicationDbContext _dbContext;

    public CurrencyRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Currency?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _dbContext.Currencies.FirstOrDefaultAsync(c => c.Id == code, cancellationToken);
}
