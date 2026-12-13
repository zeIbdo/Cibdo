namespace Cibdo.Api.Endpoints.Transfers;

public sealed record CreateTransferRequest(string Recipient, string Currency, long Amount, string? Note);
