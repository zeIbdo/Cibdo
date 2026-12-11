using Cibdo.Domain.Common;

namespace Cibdo.Application.Authentication;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials",
        "The login or password is incorrect, or the account is temporarily locked. Try again later.");

    public static readonly Error InvalidRefreshToken = Error.Unauthorized(
        "Auth.InvalidRefreshToken",
        "The session has expired. Log in again.");

    public static readonly Error InvalidCurrentPassword = Error.Validation(
        "Auth.InvalidCurrentPassword",
        "The current password is incorrect, or there were too many attempts. Try again later.");

    public static readonly Error AccountSuspended = Error.Forbidden(
        "Auth.AccountSuspended",
        "This account is suspended.");
}
