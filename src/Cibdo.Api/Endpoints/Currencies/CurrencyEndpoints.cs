using Cibdo.Api.Extensions;
using Cibdo.Application.Currencies;
using Cibdo.Application.Currencies.GetCurrencies;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Currencies;

public static class CurrencyEndpoints
{
    public static IEndpointRouteBuilder MapCurrencyEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/currencies", GetCurrenciesAsync)
            .WithName("GetCurrencies")
            .WithTags("Currencies")
            .AllowAnonymous();

        return app;
    }

    private static async Task<Results<Ok<IReadOnlyList<CurrencyResponse>>, ProblemHttpResult>> GetCurrenciesAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrenciesQuery(), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }
}
