using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Authentication.Login;

public sealed record LoginCommand(string Login, string Password, string? PreviousRefreshToken = null)
    : ICommand<Result<AuthTokens>>;
