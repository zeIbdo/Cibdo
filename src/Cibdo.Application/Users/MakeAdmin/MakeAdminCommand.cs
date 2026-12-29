using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Users.MakeAdmin;

public sealed record MakeAdminCommand(string Login) : ICommand<Result>;
