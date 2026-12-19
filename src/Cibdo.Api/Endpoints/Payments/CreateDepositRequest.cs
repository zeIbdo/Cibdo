namespace Cibdo.Api.Endpoints.Payments;

public sealed record CreateDepositRequest(string Currency, long Amount);
