using Cibdo.Application.Transactions;

using FluentValidation;

namespace Cibdo.Application.Audit.GetUserAudit;

public sealed class GetUserAuditQueryValidator : AbstractValidator<GetUserAuditQuery>
{
    public const int MaxLimit = 100;

    public GetUserAuditQueryValidator()
    {
        RuleFor(q => q.Limit)
            .InclusiveBetween(1, MaxLimit)
            .When(q => q.Limit is not null);

        RuleFor(q => q.Cursor)
            .Must(cursor => HistoryCursor.TryDecode(cursor, out _))
            .WithMessage("The cursor is not valid. Use the nextCursor value from the previous page.")
            .When(q => q.Cursor is not null);
    }
}
