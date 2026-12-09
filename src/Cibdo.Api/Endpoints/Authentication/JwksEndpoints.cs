using Cibdo.Infrastructure.Authentication;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Authentication;

public static class JwksEndpoints
{
    public const string Route = "/.well-known/jwks.json";

    private const string CacheControl = "public, max-age=3600";

    public static IEndpointRouteBuilder MapJwksEndpoint(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(Route, GetJwks)
            .WithName("GetJsonWebKeySet")
            .WithTags("Authentication")
            .AllowAnonymous();

        return app;
    }

    private static Ok<JsonWebKeySetResponse> GetJwks(JwtSigningKeys signingKeys, HttpContext httpContext)
    {
        httpContext.Response.Headers.CacheControl = CacheControl;

        return TypedResults.Ok(new JsonWebKeySetResponse(signingKeys.PublicKeys));
    }
}

public sealed record JsonWebKeySetResponse(IReadOnlyList<PublicJsonWebKey> Keys);
