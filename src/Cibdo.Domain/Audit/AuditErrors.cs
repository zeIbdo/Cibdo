using Cibdo.Domain.Common;

namespace Cibdo.Domain.Audit;

public static class AuditErrors
{
    public static readonly Error InvalidAdmin = Error.Validation("Audit.InvalidAdmin", "An audit entry must name the admin who acted.");

    public static readonly Error InvalidTargetUser = Error.Validation("Audit.InvalidTargetUser", "An audit entry must name the affected user.");

    public static readonly Error OwnAccount = Error.Forbidden("Audit.OwnAccount", "Admins can't act on their own account or transfers. Ask another admin.");

    public static readonly Error InvalidReason = Error.Validation("Audit.InvalidReason", "A reason of 1-500 characters is required.");
}
