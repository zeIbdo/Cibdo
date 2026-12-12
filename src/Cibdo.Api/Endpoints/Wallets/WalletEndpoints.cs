using System.Security.Claims;

using Cibdo.Api.Extensions;
using Cibdo.Application.Wallets;
using Cibdo.Application.Wallets.GetMyWallet;
using Cibdo.Application.Wallets.OpenAccount;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Wallets;

public static class WalletEndpoints
{
    public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/wallets")
            .WithTags("Wallets")
            .RequireAuthorization();

        group.MapGet("/me", GetMyWalletAsync)
            .WithName("GetMyWallet");

        group.MapPost("/me/accounts", OpenAccountAsync)
            .WithName("OpenAccount");

        return app;
    }

    private static async Task<Results<Ok<WalletResponse>, UnauthorizedHttpResult, ProblemHttpResult>> GetMyWalletAsync(
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new GetMyWalletQuery(userId), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<Created<AccountResponse>, UnauthorizedHttpResult, ProblemHttpResult>> OpenAccountAsync(
        OpenAccountRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new OpenAccountCommand(userId, request.Currency), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Created("/api/wallets/me", result.Value);
    }
}
