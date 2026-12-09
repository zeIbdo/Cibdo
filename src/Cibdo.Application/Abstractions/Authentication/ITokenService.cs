using Cibdo.Domain.Users;

namespace Cibdo.Application.Abstractions.Authentication;

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }

    AccessToken CreateAccessToken(User user);

    GeneratedRefreshToken CreateRefreshToken();

    string HashRefreshToken(string refreshToken);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public sealed record GeneratedRefreshToken(string Token, string Hash);
