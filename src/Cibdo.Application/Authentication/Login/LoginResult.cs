using Cibdo.Application.Abstractions.Authentication;

namespace Cibdo.Application.Authentication.Login;

public sealed record LoginResult(AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
