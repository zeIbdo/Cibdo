using Cibdo.Api.Extensions;
using Cibdo.Application.Authentication.Login;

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
            .AllowAnonymous();

        return app;
    }

    private static async Task<Results<Ok<AccessTokenResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Login, request.Password), cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        var login = result.Value;
        RefreshTokenCookie.Append(httpContext.Response, login.RefreshToken, login.RefreshTokenExpiresAt);

        return TypedResults.Ok(new AccessTokenResponse(login.AccessToken.Token, login.AccessToken.ExpiresAt));
    }
}
