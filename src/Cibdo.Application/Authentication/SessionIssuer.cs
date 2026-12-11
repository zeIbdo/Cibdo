using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Users;

namespace Cibdo.Application.Authentication;

public sealed class SessionIssuer
{
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public SessionIssuer(ITokenService tokenService, IRefreshTokenRepository refreshTokenRepository)
    {
        _tokenService = tokenService;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public Result<AuthTokens> Issue(User user, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);

        var generatedRefreshToken = _tokenService.CreateRefreshToken();
        var refreshTokenResult = RefreshToken.Create(user.Id, generatedRefreshToken.Hash, now, _tokenService.RefreshTokenLifetime);
        if (refreshTokenResult.IsFailure)
        {
            return refreshTokenResult.Error;
        }

        _refreshTokenRepository.Add(refreshTokenResult.Value);

        var accessToken = _tokenService.CreateAccessToken(user);

        return new AuthTokens(accessToken, generatedRefreshToken.Token, refreshTokenResult.Value.ExpiresAt);
    }
}
