using Cibdo.Domain.Audit;

using FluentValidation;

namespace Cibdo.Application.Wallets.UnfreezeWallet;

public sealed class UnfreezeWalletCommandValidator : AbstractValidator<UnfreezeWalletCommand>
{
    public UnfreezeWalletCommandValidator()
    {
        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(AuditEntry.MaxReasonLength);
    }
}
