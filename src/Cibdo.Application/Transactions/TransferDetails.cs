namespace Cibdo.Application.Transactions;

public sealed record TransferDetails(
    Guid Id,
    Guid SenderUserId,
    string Sender,
    Guid RecipientUserId,
    string Recipient,
    string Currency,
    long Amount,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt);
