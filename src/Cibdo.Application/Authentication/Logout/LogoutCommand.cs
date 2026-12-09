using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Authentication.Logout;

public sealed record LogoutCommand(string? RefreshToken) : ICommand<Result>;
