namespace Cibdo.Application.Users.GetCurrentUser;

public sealed record CurrentUserResponse(
    Guid Id,
    string Username,
    string Email,
    string? Phone,
    string Role,
    string Status,
    DateTimeOffset CreatedAt);
