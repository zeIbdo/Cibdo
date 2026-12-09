using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Authentication.LogoutAll;

public sealed record LogoutAllCommand(Guid UserId) : ICommand<Result>;
