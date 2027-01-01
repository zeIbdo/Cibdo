using Cibdo.Domain.Common;

namespace Cibdo.Domain.Users;

public static class UserErrors
{
    public static readonly Error InvalidUsername = Error.Validation("User.InvalidUsername", "Username must be 3-30 characters, start with a letter, and contain only lowercase letters, digits and underscores.");

    public static readonly Error InvalidEmail = Error.Validation("User.InvalidEmail", "Email address is not valid.");

    public static readonly Error InvalidPhone = Error.Validation("User.InvalidPhone", "Phone number must be in international format, e.g. +994501234567.");

    public static readonly Error InvalidPasswordHash = Error.Validation("User.InvalidPasswordHash", "Password hash can't be empty.");

    public static readonly Error InvalidTier = Error.Validation("User.InvalidTier", "Tier is not valid.");

    public static readonly Error AlreadyInTier = Error.Conflict("User.AlreadyInTier", "This user is already in this tier.");

    public static readonly Error UsernameTaken = Error.Conflict("User.UsernameTaken", "This username is already taken.");

    public static readonly Error EmailTaken = Error.Conflict("User.EmailTaken", "This email is already registered.");

    public static readonly Error PhoneTaken = Error.Conflict(
        "User.PhoneTaken",
        "This phone number is already registered.");

    public static readonly Error AlreadySuspended = Error.Conflict("User.AlreadySuspended", "This user is already suspended.");

    public static readonly Error AlreadyActive = Error.Conflict("User.AlreadyActive", "This user is already active.");

    public static readonly Error AlreadyAdmin = Error.Conflict("User.AlreadyAdmin", "This user is already an admin.");

    public static readonly Error NotFound = Error.NotFound("User.NotFound", "The user was not found.");
}
