using Cibdo.Domain.Payments;

using FluentValidation;

namespace Cibdo.Application.Payments.CreateWithdrawal;

public sealed class CreateWithdrawalCommandValidator : AbstractValidator<CreateWithdrawalCommand>
{
    public CreateWithdrawalCommandValidator()
    {
        RuleFor(c => c.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(PaymentOrder.MaxIdempotencyKeyLength);

        RuleFor(c => c.Currency)
            .NotEmpty()
            .Matches("^[a-zA-Z]{3}$")
            .WithMessage("Currency must be a 3-letter code, for example USD.");

        RuleFor(c => c.Amount)
            .GreaterThan(0);
    }
}
