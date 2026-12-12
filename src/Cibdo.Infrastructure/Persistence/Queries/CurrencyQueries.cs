using Cibdo.Application.Currencies;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class CurrencyQueries : ICurrencyQueries
{
    private readonly ApplicationDbContext _dbContext;

    public CurrencyQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CurrencyResponse>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Currencies
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Id)
            .Select(c => new CurrencyResponse(c.Id, c.DecimalPlaces))
            .ToListAsync(cancellationToken);
}
