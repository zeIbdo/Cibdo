using Cibdo.Api.Authorization;
using Cibdo.Infrastructure.Authentication;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Cibdo.Api.Extensions;

public static class AuthenticationExtensions
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, JwtSigningKeys>((bearer, jwtOptions, signingKeys) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwtOptions.Value.Issuer,
                    ValidAudience = jwtOptions.Value.Audience,
                    IssuerSigningKeys = signingKeys.All,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    ValidTypes = [JwtTokenService.AccessTokenType],
                    ClockSkew = ClockSkew,
                    NameClaimType = JwtTokenService.UsernameClaim,
                    RoleClaimType = JwtTokenService.RoleClaim
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminRequirement.PolicyName, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new AdminRequirement()));
        services.AddScoped<IAuthorizationHandler, AdminRequirementHandler>();

        return services;
    }
}
