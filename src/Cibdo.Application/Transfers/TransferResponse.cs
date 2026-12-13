namespace Cibdo.Application.Transfers;

public sealed record TransferResponse(
    Guid Id,
    string Recipient,
    string Currency,
    long Amount,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);
