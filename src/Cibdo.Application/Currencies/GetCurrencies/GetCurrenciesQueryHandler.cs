using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Currencies.GetCurrencies;

public sealed class GetCurrenciesQueryHandler : IQueryHandler<GetCurrenciesQuery, Result<IReadOnlyList<CurrencyResponse>>>
{
    private readonly ICurrencyQueries _currencyQueries;

    public GetCurrenciesQueryHandler(ICurrencyQueries currencyQueries)
    {
        _currencyQueries = currencyQueries;
    }

    public async ValueTask<Result<IReadOnlyList<CurrencyResponse>>> Handle(GetCurrenciesQuery query, CancellationToken cancellationToken)
    {
        var currencies = await _currencyQueries.GetActiveAsync(cancellationToken);

        return Result.Success(currencies);
    }
}
