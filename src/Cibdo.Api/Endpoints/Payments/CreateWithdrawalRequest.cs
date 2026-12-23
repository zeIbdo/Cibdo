namespace Cibdo.Api.Endpoints.Payments;

public sealed record CreateWithdrawalRequest(string Currency, long Amount);
