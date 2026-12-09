using Cibdo.Infrastructure.Authentication;

using System.Globalization;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Cibdo.Api.Endpoints.Authentication;

public static class JwksEndpoints
{
    public const string Route = "/.well-known/jwks.json";

    public static IEndpointRouteBuilder MapJwksEndpoint(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(Route, GetJwks)
            .WithName("GetJsonWebKeySet")
            .WithTags("Authentication")
            .AllowAnonymous();

        return app;
    }

    private static Ok<JsonWebKeySetResponse> GetJwks(
        JwtSigningKeys signingKeys,
        IOptions<JwtOptions> jwtOptions,
        HttpContext httpContext)
    {
        var maxAgeSeconds = (int)jwtOptions.Value.JwksCacheDuration.TotalSeconds;
        httpContext.Response.Headers.CacheControl = $"public, max-age={maxAgeSeconds.ToString(CultureInfo.InvariantCulture)}";

        return TypedResults.Ok(new JsonWebKeySetResponse(signingKeys.PublicKeys));
    }
}

public sealed record JsonWebKeySetResponse(IReadOnlyList<PublicJsonWebKey> Keys);
