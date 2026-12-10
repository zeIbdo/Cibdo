using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Users.GetCurrentUser;

public sealed record GetCurrentUserQuery(Guid UserId) : IQuery<Result<CurrentUserResponse>>;
