using Cibdo.Domain.Common;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Users.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler : IQueryHandler<GetCurrentUserQuery, Result<CurrentUserResponse>>
{
    private readonly IUserRepository _userRepository;

    public GetCurrentUserQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async ValueTask<Result<CurrentUserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        return new CurrentUserResponse(
            user.Id,
            user.Username,
            user.Email,
            user.Phone,
            user.Role.ToString(),
            user.Status.ToString(),
            user.CreatedAt);
    }
}
