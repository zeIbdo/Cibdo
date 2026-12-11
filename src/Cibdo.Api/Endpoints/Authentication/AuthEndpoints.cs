using System.Security.Claims;

using Cibdo.Api.Extensions;
using Cibdo.Application.Authentication;
using Cibdo.Application.Authentication.ChangePassword;
using Cibdo.Application.Authentication.Login;
using Cibdo.Application.Authentication.Logout;
using Cibdo.Application.Authentication.LogoutAll;
using Cibdo.Application.Authentication.Refresh;
using Cibdo.Domain.Common;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Authentication;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/login", LoginAsync)
            .WithName("Login")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy);

        group.MapPost("/refresh", RefreshAsync)
            .WithName("RefreshTokens")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingExtensions.AuthPolicy);

        group.MapPost("/logout", LogoutAsync)
            .WithName("Logout")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingExtensions.AuthPolicy);

        group.MapPost("/logout-all", LogoutAllAsync)
            .WithName("LogoutAll")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingExtensions.AuthPolicy);

        group.MapPost("/change-password", ChangePasswordAsync)
            .WithName("ChangePassword")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy);

        return app;
    }

    private static async Task<Results<Ok<AccessTokenResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var previousRefreshToken = httpContext.Request.Cookies[RefreshTokenCookie.Name];
        var command = new LoginCommand(request.Login, request.Password, previousRefreshToken);

        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure ? result.ToProblem() : IssueTokens(result.Value, httpContext);
    }

    private static async Task<Results<Ok<AccessTokenResponse>, ProblemHttpResult>> RefreshAsync(
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var refreshToken = httpContext.Request.Cookies[RefreshTokenCookie.Name];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Result.Failure(AuthErrors.InvalidRefreshToken).ToProblem();
        }

        var result = await sender.Send(new RefreshTokensCommand(refreshToken), cancellationToken);

        return result.IsFailure ? result.ToProblem() : IssueTokens(result.Value, httpContext);
    }

    private static async Task<NoContent> LogoutAsync(
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var refreshToken = httpContext.Request.Cookies[RefreshTokenCookie.Name];

        await sender.Send(new LogoutCommand(refreshToken), cancellationToken);

        RefreshTokenCookie.Delete(httpContext.Response);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> LogoutAllAsync(
        ClaimsPrincipal user,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        await sender.Send(new LogoutAllCommand(userId), cancellationToken);

        RefreshTokenCookie.Delete(httpContext.Response);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<AccessTokenResponse>, UnauthorizedHttpResult, ProblemHttpResult>> ChangePasswordAsync(
        ChangePasswordRequest request,
        ClaimsPrincipal user,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (user.GetUserId() is not { } userId)
        {
            return TypedResults.Unauthorized();
        }

        var command = new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure ? result.ToProblem() : IssueTokens(result.Value, httpContext);
    }

    private static Ok<AccessTokenResponse> IssueTokens(AuthTokens tokens, HttpContext httpContext)
    {
        RefreshTokenCookie.Append(httpContext.Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);

        return TypedResults.Ok(new AccessTokenResponse(tokens.AccessToken.Token, tokens.AccessToken.ExpiresAt));
    }
}
