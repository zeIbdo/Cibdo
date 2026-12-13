using System.Security.Claims;

using Cibdo.Api.Extensions;
using Cibdo.Application.Abstractions.Idempotency;
using Cibdo.Application.Transfers;
using Cibdo.Application.Transfers.CreateTransfer;
using Cibdo.Application.Transfers.GetTransfer;
using Cibdo.Domain.Common;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Cibdo.Api.Endpoints.Transfers;

public static class TransferEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";
    public const string IdempotentReplayedHeader = "Idempotent-Replayed";

    public static IEndpointRouteBuilder MapTransferEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/transfers")
            .WithTags("Transfers")
            .RequireAuthorization();

        group.MapPost("/", CreateTransferAsync)
            .WithName("CreateTransfer");

        group.MapGet("/{id:guid}", GetTransferAsync)
            .WithName("GetTransfer");

        return app;
    }

    private static async Task<Results<Created<TransferResponse>, UnauthorizedHttpResult, ProblemHttpResult>> CreateTransferAsync(
        CreateTransferRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        ClaimsPrincipal user,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure(IdempotencyErrors.KeyMissing).ToProblem();
        }

        var command = new CreateTransferCommand(userId, idempotencyKey, request.Recipient, request.Currency, request.Amount, request.Note);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        if (result.Value.Replayed)
        {
            httpContext.Response.Headers[IdempotentReplayedHeader] = "true";
        }

        return TypedResults.Created($"/api/transfers/{result.Value.Transfer.Id}", result.Value.Transfer);
    }

    private static async Task<Results<Ok<TransferDetailsResponse>, UnauthorizedHttpResult, ProblemHttpResult>> GetTransferAsync(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new GetTransferQuery(userId, id), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }
}
