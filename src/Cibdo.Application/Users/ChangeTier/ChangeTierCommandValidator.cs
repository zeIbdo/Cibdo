using Cibdo.Domain.Audit;
using Cibdo.Domain.Tiers;

using FluentValidation;

namespace Cibdo.Application.Users.ChangeTier;

public sealed class ChangeTierCommandValidator : AbstractValidator<ChangeTierCommand>
{
    public ChangeTierCommandValidator()
    {
        RuleFor(c => c.Tier)
            .NotEmpty()
            .MaximumLength(Tier.MaxNameLength);

        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(AuditEntry.MaxReasonLength);
    }
}
