using System.Security.Claims;

using Cibdo.Api.Authorization;
using Cibdo.Api.Extensions;
using Cibdo.Application.Audit;
using Cibdo.Application.Audit.GetUserAudit;
using Cibdo.Application.Transactions;
using Cibdo.Application.Transactions.GetMyTransactions;
using Cibdo.Application.Transfers.ReverseTransfer;
using Cibdo.Application.Users.ChangeTier;
using Cibdo.Application.Users.FindUser;
using Cibdo.Application.Wallets.FreezeWallet;
using Cibdo.Application.Wallets.UnfreezeWallet;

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

        group.MapGet("/users/{userId:guid}/audit", GetUserAuditAsync)
            .WithName("GetUserAudit");

        group.MapPost("/users/{userId:guid}/wallet/freeze", FreezeWalletAsync)
            .WithName("FreezeWallet");

        group.MapPost("/users/{userId:guid}/wallet/unfreeze", UnfreezeWalletAsync)
            .WithName("UnfreezeWallet");

        group.MapPost("/users/{userId:guid}/tier", ChangeTierAsync)
            .WithName("ChangeTier");

        group.MapPost("/transfers/{transferId:guid}/reverse", ReverseTransferAsync)
            .WithName("ReverseTransfer");

        return app;
    }

    private static async Task<Results<NoContent, UnauthorizedHttpResult, ProblemHttpResult>> FreezeWalletAsync(
        Guid userId,
        AdminActionRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } adminId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new FreezeWalletCommand(adminId, userId, request.Reason), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, UnauthorizedHttpResult, ProblemHttpResult>> UnfreezeWalletAsync(
        Guid userId,
        AdminActionRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } adminId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new UnfreezeWalletCommand(adminId, userId, request.Reason), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, UnauthorizedHttpResult, ProblemHttpResult>> ChangeTierAsync(
        Guid userId,
        ChangeTierRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } adminId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new ChangeTierCommand(adminId, userId, request.Tier, request.Reason), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.NoContent();
    }

    private static async Task<Results<Ok<ReverseTransferResponse>, UnauthorizedHttpResult, ProblemHttpResult>> ReverseTransferAsync(
        Guid transferId,
        ReverseTransferRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } adminId)
        {
            return TypedResults.Unauthorized();
        }

        var command = new ReverseTransferCommand(adminId, transferId, request.CoverShortfall, request.Reason);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<Ok<AuditPage>, ProblemHttpResult>> GetUserAuditAsync(
        Guid userId,
        ISender sender,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUserAuditQuery(userId, limit, cursor), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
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
