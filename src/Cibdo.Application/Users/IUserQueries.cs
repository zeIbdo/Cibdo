using Cibdo.Application.Users.FindUser;

namespace Cibdo.Application.Users;

public interface IUserQueries
{
    Task<bool> IsActiveAdminAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UserOverview?> FindByLoginAsync(string login, CancellationToken cancellationToken = default);
}
