using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Authentication.Login;

public sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<AuthTokens>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly SessionIssuer _sessionIssuer;
    private readonly FailedLoginRecorder _failedLoginRecorder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        SessionIssuer sessionIssuer,
        FailedLoginRecorder failedLoginRecorder,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _sessionIssuer = sessionIssuer;
        _failedLoginRecorder = failedLoginRecorder;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<AuthTokens>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = _timeProvider.GetUtcNow();
        var login = command.Login.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByUsernameOrEmailAsync(login, cancellationToken);

        var verification = _passwordHasher.Verify(command.Password, user?.PasswordHash);

        if (user is null || user.IsLockedOut(now))
        {
            return AuthErrors.InvalidCredentials;
        }

        if (verification == PasswordVerification.Failed)
        {
            await _failedLoginRecorder.RecordAsync(user, now, cancellationToken);
            return AuthErrors.InvalidCredentials;
        }

        if (user.Status == UserStatus.Suspended)
        {
            return AuthErrors.AccountSuspended;
        }

        if (verification == PasswordVerification.SuccessRehashNeeded)
        {
            var rehashResult = user.ChangePasswordHash(_passwordHasher.Hash(command.Password));
            if (rehashResult.IsFailure)
            {
                return rehashResult.Error;
            }
        }

        user.RecordSuccessfulLogin();
        await RevokePreviousSessionAsync(command.PreviousRefreshToken, now, cancellationToken);

        var tokensResult = _sessionIssuer.Issue(user, now);
        if (tokensResult.IsFailure)
        {
            return tokensResult.Error;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return tokensResult;
    }

    private async Task RevokePreviousSessionAsync(string? previousRefreshToken, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(previousRefreshToken))
        {
            return;
        }

        var tokenHash = _tokenService.HashRefreshToken(previousRefreshToken);
        var previousToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (previousToken is not null)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(previousToken.FamilyId, now, cancellationToken);
        }
    }
}
