namespace Cibdo.Application.Transfers;

public sealed record TransferDetailsResponse(
    Guid Id,
    string Sender,
    string Recipient,
    string Currency,
    long Amount,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);
