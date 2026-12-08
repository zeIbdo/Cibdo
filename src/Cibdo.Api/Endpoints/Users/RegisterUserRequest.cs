namespace Cibdo.Api.Endpoints.Users;

public sealed record RegisterUserRequest(string Username, string Email, string Password, string? Phone);
