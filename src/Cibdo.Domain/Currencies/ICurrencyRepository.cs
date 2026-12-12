namespace Cibdo.Domain.Currencies;

public interface ICurrencyRepository
{
    Task<Currency?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
