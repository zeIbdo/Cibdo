using System.Security.Claims;

using Cibdo.Api.Extensions;
using Cibdo.Application.Abstractions.Idempotency;
using Cibdo.Application.Payments;
using Cibdo.Application.Payments.CreateDeposit;
using Cibdo.Application.Payments.CreateWithdrawal;
using Cibdo.Application.Payments.GetPayment;
using Cibdo.Domain.Common;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Cibdo.Api.Endpoints.Payments;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api")
            .WithTags("Payments")
            .RequireAuthorization();

        group.MapPost("/deposits", CreateDepositAsync)
            .WithName("CreateDeposit")
            .RequireRateLimiting(RateLimitingExtensions.MoneyPolicy);

        group.MapPost("/withdrawals", CreateWithdrawalAsync)
            .WithName("CreateWithdrawal")
            .RequireRateLimiting(RateLimitingExtensions.MoneyPolicy);

        group.MapGet("/payments/{id:guid}", GetPaymentAsync)
            .WithName("GetPayment");

        return app;
    }

    private static async Task<Results<Accepted<PaymentOrderResponse>, UnauthorizedHttpResult, ProblemHttpResult>> CreateDepositAsync(
        CreateDepositRequest request,
        [FromHeader(Name = IdempotencyHeaders.Key)] string? idempotencyKey,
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

        var result = await sender.Send(
            new CreateDepositCommand(userId, idempotencyKey, request.Currency, request.Amount),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        if (result.Value.Replayed)
        {
            httpContext.Response.Headers[IdempotencyHeaders.Replayed] = "true";
        }

        return TypedResults.Accepted($"/api/payments/{result.Value.Payment.Id}", result.Value.Payment);
    }

    private static async Task<Results<Accepted<PaymentOrderResponse>, UnauthorizedHttpResult, ProblemHttpResult>> CreateWithdrawalAsync(
        CreateWithdrawalRequest request,
        [FromHeader(Name = IdempotencyHeaders.Key)] string? idempotencyKey,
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

        var result = await sender.Send(
            new CreateWithdrawalCommand(userId, idempotencyKey, request.Currency, request.Amount),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        if (result.Value.Replayed)
        {
            httpContext.Response.Headers[IdempotencyHeaders.Replayed] = "true";
        }

        return TypedResults.Accepted($"/api/payments/{result.Value.Payment.Id}", result.Value.Payment);
    }

    private static async Task<Results<Ok<PaymentOrderResponse>, UnauthorizedHttpResult, ProblemHttpResult>> GetPaymentAsync(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await sender.Send(new GetPaymentQuery(userId, id), cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok(result.Value);
    }
}
