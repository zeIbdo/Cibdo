using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Users.FindUser;

public sealed record FindUserQuery(string Login) : IQuery<Result<UserOverview>>;
