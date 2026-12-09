namespace Cibdo.Api.Endpoints.Authentication;

public sealed record AccessTokenResponse(string AccessToken, DateTimeOffset ExpiresAt);
