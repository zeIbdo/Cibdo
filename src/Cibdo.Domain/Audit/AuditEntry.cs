using Cibdo.Domain.Common;

namespace Cibdo.Domain.Audit;

public sealed class AuditEntry : Entity<Guid>, IHasCreatedAt
{
    public const int MaxReasonLength = 500;
    public const int MaxDetailsLength = 200;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid AdminId { get; private set; }
    public AuditAction Action { get; private set; }
    public Guid TargetUserId { get; private set; }
    public Guid? LedgerTransactionId { get; private set; }
    public string? Details { get; private set; }
    public string Reason { get; private set; }

    private AuditEntry()
    {
        Reason = null!;
    }

    private AuditEntry(
        Guid id,
        Guid adminId,
        AuditAction action,
        Guid targetUserId,
        string reason,
        Guid? ledgerTransactionId,
        string? details) : base(id)
    {
        AdminId = adminId;
        Action = action;
        TargetUserId = targetUserId;
        Reason = reason;
        LedgerTransactionId = ledgerTransactionId;
        Details = details;
    }

    public static Result<AuditEntry> Create(
        Guid adminId,
        AuditAction action,
        Guid targetUserId,
        string reason,
        Guid? ledgerTransactionId = null,
        string? details = null)
    {
        if (adminId == Guid.Empty)
        {
            return AuditErrors.InvalidAdmin;
        }

        if (targetUserId == Guid.Empty)
        {
            return AuditErrors.InvalidTargetUser;
        }

        if (adminId == targetUserId)
        {
            return AuditErrors.OwnAccount;
        }

        var trimmedReason = reason?.Trim();
        if (string.IsNullOrEmpty(trimmedReason) || trimmedReason.Length > MaxReasonLength)
        {
            return AuditErrors.InvalidReason;
        }

        return new AuditEntry(Guid.CreateVersion7(), adminId, action, targetUserId, trimmedReason, ledgerTransactionId, details);
    }
}
