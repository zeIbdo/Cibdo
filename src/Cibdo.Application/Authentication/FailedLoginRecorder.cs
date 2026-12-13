using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Users;

namespace Cibdo.Application.Authentication;

public sealed class FailedLoginRecorder
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FailedLoginRecorder(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task RecordAsync(User user, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _userRepository.LockAndReloadAsync(user, cancellationToken);

        if (user.IsLockedOut(now))
        {
            return;
        }

        user.RecordFailedLogin(now);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
