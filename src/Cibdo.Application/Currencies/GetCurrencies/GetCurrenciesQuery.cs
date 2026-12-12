using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Currencies.GetCurrencies;

public sealed record GetCurrenciesQuery : IQuery<Result<IReadOnlyList<CurrencyResponse>>>;
