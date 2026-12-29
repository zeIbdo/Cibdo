using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Common;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Users.MakeAdmin;

public sealed class MakeAdminCommandHandler : ICommandHandler<MakeAdminCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MakeAdminCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(MakeAdminCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await _userRepository.GetByUsernameOrEmailAsync(command.Login.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var result = user.MakeAdmin();
        if (result.IsFailure)
        {
            return result;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
