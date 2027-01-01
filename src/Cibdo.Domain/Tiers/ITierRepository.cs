namespace Cibdo.Domain.Tiers;

public interface ITierRepository
{
    Task<Tier> GetDefaultAsync(CancellationToken cancellationToken = default);

    Task<Tier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Tier?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}
