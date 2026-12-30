using Cibdo.Domain.Audit;

using FluentValidation;

namespace Cibdo.Application.Transfers.ReverseTransfer;

public sealed class ReverseTransferCommandValidator : AbstractValidator<ReverseTransferCommand>
{
    public ReverseTransferCommandValidator()
    {
        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(AuditEntry.MaxReasonLength);
    }
}
