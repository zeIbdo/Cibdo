namespace Cibdo.Application.Audit;

public sealed record AuditEntryResponse(
    Guid Id,
    string Admin,
    string Action,
    string Reason,
    Guid? LedgerTransactionId,
    DateTimeOffset CreatedAt);
