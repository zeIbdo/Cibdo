using Cibdo.Api.Extensions;
using Cibdo.Application.Users.Register;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/users").WithTags("Users");

        group.MapPost("/register", RegisterAsync)
            .WithName("RegisterUser")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy);

        return app;
    }

    private static async Task<Results<Created<RegisterUserResponse>, ProblemHttpResult>> RegisterAsync(
        RegisterUserRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(request.Username, request.Email, request.Password, request.Phone);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        return TypedResults.Created($"/api/users/{result.Value}", new RegisterUserResponse(result.Value));
    }
}
