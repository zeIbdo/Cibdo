namespace Cibdo.Domain.Tiers;

public interface ITierRepository
{
    Task<Tier> GetDefaultAsync(CancellationToken cancellationToken = default);
}
