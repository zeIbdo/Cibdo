namespace Cibdo.Application.Audit;

public sealed record AuditEntryResponse(
    Guid Id,
    string Admin,
    string Action,
    string Reason,
    string? Details,
    Guid? LedgerTransactionId,
    DateTimeOffset CreatedAt);
