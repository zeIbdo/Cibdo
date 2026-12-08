using Cibdo.Domain.Common;

namespace Cibdo.Domain.RefreshTokens;

public static class RefreshTokenErrors
{
    public static readonly Error InvalidUser = Error.Validation("RefreshToken.InvalidUser", "Refresh token must belong to a valid user.");

    public static readonly Error InvalidTokenHash = Error.Validation("RefreshToken.InvalidTokenHash", "Refresh token hash is required.");

    public static readonly Error InvalidLifetime = Error.Validation("RefreshToken.InvalidLifetime", "Refresh token lifetime must be positive.");

    public static readonly Error NotActive = Error.Conflict("RefreshToken.NotActive", "This refresh token is used, revoked or expired.");
}
