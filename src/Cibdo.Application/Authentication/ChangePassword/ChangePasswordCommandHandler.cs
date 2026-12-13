using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Authentication.ChangePassword;

public sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result<AuthTokens>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SessionIssuer _sessionIssuer;
    private readonly FailedLoginRecorder _failedLoginRecorder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ChangePasswordCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        SessionIssuer sessionIssuer,
        FailedLoginRecorder failedLoginRecorder,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _sessionIssuer = sessionIssuer;
        _failedLoginRecorder = failedLoginRecorder;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<AuthTokens>> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = _timeProvider.GetUtcNow();

        var user = await _userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        if (user.Status == UserStatus.Suspended)
        {
            return AuthErrors.AccountSuspended;
        }

        if (user.IsLockedOut(now))
        {
            return AuthErrors.InvalidCurrentPassword;
        }

        if (_passwordHasher.Verify(command.CurrentPassword, user.PasswordHash) == PasswordVerification.Failed)
        {
            await _failedLoginRecorder.RecordAsync(user, now, cancellationToken);
            return AuthErrors.InvalidCurrentPassword;
        }

        var changeResult = user.ChangePasswordHash(_passwordHasher.Hash(command.NewPassword));
        if (changeResult.IsFailure)
        {
            return changeResult.Error;
        }

        user.RecordSuccessfulLogin();

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, now, cancellationToken);

        var tokensResult = _sessionIssuer.Issue(user, now);
        if (tokensResult.IsFailure)
        {
            return tokensResult.Error;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return tokensResult;
    }
}
