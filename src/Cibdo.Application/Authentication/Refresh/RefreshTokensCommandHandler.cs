using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Authentication.Refresh;

public sealed class RefreshTokensCommandHandler : ICommandHandler<RefreshTokensCommand, Result<AuthTokens>>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public RefreshTokensCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<AuthTokens>> Handle(RefreshTokensCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = _timeProvider.GetUtcNow();
        var tokenHash = _tokenService.HashRefreshToken(command.RefreshToken);

        var refreshToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (refreshToken is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        if (refreshToken.UsedAt is not null)
        {
            if (!refreshToken.IsWithinReuseGracePeriod(now))
            {
                await _refreshTokenRepository.RevokeFamilyAsync(refreshToken.FamilyId, now, cancellationToken);
            }

            return AuthErrors.InvalidRefreshToken;
        }

        if (!refreshToken.IsActive(now))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var user = await _userRepository.GetByIdAsync(refreshToken.UserId, cancellationToken);
        if (user is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        if (user.Status == UserStatus.Suspended)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(refreshToken.FamilyId, now, cancellationToken);
            return AuthErrors.AccountSuspended;
        }

        var generatedRefreshToken = _tokenService.CreateRefreshToken();
        var successorResult = refreshToken.Rotate(generatedRefreshToken.Hash, now, _tokenService.RefreshTokenLifetime);
        if (successorResult.IsFailure)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        _refreshTokenRepository.Add(successorResult.Value);
        var accessToken = _tokenService.CreateAccessToken(user);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return new AuthTokens(accessToken, generatedRefreshToken.Token, successorResult.Value.ExpiresAt);
    }
}
