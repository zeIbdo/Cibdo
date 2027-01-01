using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;

using Cibdo.Domain.Common;

namespace Cibdo.Domain.Users;

public sealed class User : Entity<Guid>, IHasTimestamps
{
    public const int MaxUsernameLength = 30;
    public const int MinUsernameLength = 3;
    public const int MaxEmailLength = 254;
    public const int MaxPhoneLength = 20;
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public string Username { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string? Phone { get; private set; }
    public Guid TierId { get; private set; }
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    private User()
    {
        Username = null!;
        Email = null!;
        PasswordHash = null!;
    }
    private User(Guid id, string username, string email, string passwordHash, UserRole role, UserStatus status, Guid tierId, string? phone) : base(id)
    {
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        Phone = phone;
        Role = role;
        Status = status;
        TierId = tierId;
    }
    public static Result<User> Create(string username, string email, string passwordHash, Guid tierId, string? phone = null)
    {
        if (!TryNormalizeUsername(username, out var normalizedUsername))
        {
            return UserErrors.InvalidUsername;
        }
        if (!TryNormalizeEmail(email, out var normalizedEmail))
        {
            return UserErrors.InvalidEmail;
        }
        if (!TryNormalizePhone(phone, out var normalizedPhone))
        {
            return UserErrors.InvalidPhone;
        }
        if (tierId == Guid.Empty)
        {
            return UserErrors.InvalidTier;
        }
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return UserErrors.InvalidPasswordHash;
        }
        return new User(Guid.CreateVersion7(), normalizedUsername, normalizedEmail, passwordHash, UserRole.User, UserStatus.Active, tierId, normalizedPhone);
    }

    public Result Suspend()
    {
        if (Status == UserStatus.Suspended)
        {
            return UserErrors.AlreadySuspended;
        }
        Status = UserStatus.Suspended;
        return Result.Success();
    }
    public Result Reactivate()
    {
        if (Status == UserStatus.Active)
        {
            return UserErrors.AlreadyActive;
        }
        Status = UserStatus.Active;
        return Result.Success();
    }
    public Result MakeAdmin()
    {
        if (Role == UserRole.Admin)
        {
            return UserErrors.AlreadyAdmin;
        }

        Role = UserRole.Admin;
        return Result.Success();
    }

    public Result ChangeTier(Guid tierId)
    {
        if (tierId == Guid.Empty)
        {
            return UserErrors.InvalidTier;
        }

        if (tierId == TierId)
        {
            return UserErrors.AlreadyInTier;
        }

        TierId = tierId;
        return Result.Success();
    }

    public Result ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return UserErrors.InvalidPasswordHash;
        }

        PasswordHash = passwordHash;
        return Result.Success();
    }
    public bool IsLockedOut(DateTimeOffset now) => LockedUntil > now;

    public void RecordFailedLogin(DateTimeOffset now)
    {
        FailedLoginAttempts++;

        if (FailedLoginAttempts >= MaxFailedLoginAttempts)
        {
            LockedUntil = now + LockoutDuration;
            FailedLoginAttempts = 0;
        }
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginAttempts = 0;
        LockedUntil = null;
    }

    private static bool TryNormalizeUsername(string? username, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (username is null)
        {
            return false;
        }

        var candidate = username.Trim().ToLowerInvariant();

        if (candidate.Length < MinUsernameLength || candidate.Length > MaxUsernameLength)
        {
            return false;
        }

        if (!char.IsAsciiLetterLower(candidate[0]))
        {
            return false;
        }

        if (!candidate.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_'))
        {
            return false;
        }

        normalized = candidate;
        return true;
    }

    private static bool TryNormalizeEmail(string? email, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (email is null)
        {
            return false;
        }

        var candidate = email.Trim().ToLowerInvariant();

        if (candidate.Length == 0 || candidate.Length > MaxEmailLength)
        {
            return false;
        }

        if (!MailAddress.TryCreate(candidate, out var address)
            || address.Address != candidate
            || !address.Host.Contains('.'))
        {
            return false;
        }

        normalized = candidate;
        return true;
    }

    private static bool TryNormalizePhone(string? phone, out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(phone))
        {
            return true;
        }

        var candidate = new string(phone.Where(c => c != ' ' && c != '-').ToArray());

        if (candidate.Length < 9 || candidate.Length > 16 || candidate[0] != '+')
        {
            return false;
        }

        if (!candidate.Skip(1).All(char.IsAsciiDigit))
        {
            return false;
        }

        normalized = candidate;
        return true;
    }
}
