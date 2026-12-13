using Cibdo.Domain.Ledger;
using Cibdo.Domain.Users;

using FluentValidation;

namespace Cibdo.Application.Transfers.CreateTransfer;

public sealed class CreateTransferCommandValidator : AbstractValidator<CreateTransferCommand>
{
    public CreateTransferCommandValidator()
    {
        RuleFor(c => c.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(LedgerTransaction.MaxIdempotencyKeyLength);

        RuleFor(c => c.Recipient)
            .NotEmpty()
            .MaximumLength(User.MaxEmailLength);

        RuleFor(c => c.Currency)
            .NotEmpty()
            .Matches("^[a-zA-Z]{3}$")
            .WithMessage("Currency must be a 3-letter code, for example USD.");

        RuleFor(c => c.Amount)
            .GreaterThan(0);
    }
}
