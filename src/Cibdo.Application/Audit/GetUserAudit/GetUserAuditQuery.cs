using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Audit.GetUserAudit;

public sealed record GetUserAuditQuery(Guid UserId, int? Limit, string? Cursor) : IQuery<Result<AuditPage>>;
