using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;

using Mediator;

namespace Cibdo.Application.Authentication.Logout;

public sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;

    public LogoutCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        TimeProvider timeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Result.Success();
        }

        var tokenHash = _tokenService.HashRefreshToken(command.RefreshToken);
        var refreshToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (refreshToken is not null)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(refreshToken.FamilyId, _timeProvider.GetUtcNow(), cancellationToken);
        }

        return Result.Success();
    }
}
