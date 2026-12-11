using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Authentication.ChangePassword;

public sealed record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword)
    : ICommand<Result<AuthTokens>>;
