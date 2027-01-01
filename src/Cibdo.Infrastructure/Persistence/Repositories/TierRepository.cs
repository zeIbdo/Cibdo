using Cibdo.Domain.Tiers;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class TierRepository : ITierRepository
{
    private readonly ApplicationDbContext _dbContext;

    public TierRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Tier> GetDefaultAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Tiers
            .Include(t => t.Limits)
            .FirstAsync(t => t.Id == SeedData.StandardTierId, cancellationToken);

    public Task<Tier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Tiers
            .Include(t => t.Limits)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<Tier?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var tiers = await _dbContext.Tiers
            .Include(t => t.Limits)
            .ToListAsync(cancellationToken);

        return tiers.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
