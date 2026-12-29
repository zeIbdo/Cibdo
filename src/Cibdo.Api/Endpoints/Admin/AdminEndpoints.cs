using Cibdo.Api.Authorization;
using Cibdo.Api.Extensions;
using Cibdo.Application.Transactions;
using Cibdo.Application.Transactions.GetMyTransactions;
using Cibdo.Application.Users.FindUser;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Admin;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(AdminRequirement.PolicyName);

        group.MapGet("/users", FindUserAsync)
            .WithName("FindUser");

        group.MapGet("/users/{userId:guid}/transactions", GetUserTransactionsAsync)
            .WithName("GetUserTransactions");

        return app;
    }

    private static async Task<Results<Ok<UserOverview>, ProblemHttpResult>> FindUserAsync(
        string login,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new FindUserQuery(login), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<Ok<TransactionPage>, ProblemHttpResult>> GetUserTransactionsAsync(
        Guid userId,
        ISender sender,
        string? currency,
        string? direction,
        string? type,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken)
    {
        var query = new GetMyTransactionsQuery(userId, currency, direction, type, from, to, limit, cursor);
        var result = await sender.Send(query, cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }
}
