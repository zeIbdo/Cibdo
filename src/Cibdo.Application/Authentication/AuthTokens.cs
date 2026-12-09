using Cibdo.Application.Abstractions.Authentication;

namespace Cibdo.Application.Authentication;

public sealed record AuthTokens(AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
