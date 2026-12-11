namespace Cibdo.Api.Endpoints.Authentication;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
