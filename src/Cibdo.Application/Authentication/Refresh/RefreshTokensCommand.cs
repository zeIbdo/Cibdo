using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Authentication.Refresh;

public sealed record RefreshTokensCommand(string RefreshToken) : ICommand<Result<AuthTokens>>;
