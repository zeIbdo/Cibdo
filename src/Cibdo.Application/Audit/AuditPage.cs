namespace Cibdo.Application.Audit;

public sealed record AuditPage(IReadOnlyList<AuditEntryResponse> Items, string? NextCursor);
