using Cibdo.Domain.Audit;

using FluentValidation;

namespace Cibdo.Application.Wallets.FreezeWallet;

public sealed class FreezeWalletCommandValidator : AbstractValidator<FreezeWalletCommand>
{
    public FreezeWalletCommandValidator()
    {
        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(AuditEntry.MaxReasonLength);
    }
}
