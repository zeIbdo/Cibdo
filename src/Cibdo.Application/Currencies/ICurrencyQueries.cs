namespace Cibdo.Application.Currencies;

public interface ICurrencyQueries
{
    Task<IReadOnlyList<CurrencyResponse>> GetActiveAsync(CancellationToken cancellationToken = default);
}
