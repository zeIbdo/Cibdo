using Cibdo.Domain.Payments;

using FluentValidation;

namespace Cibdo.Application.Payments.CreateDeposit;

public sealed class CreateDepositCommandValidator : AbstractValidator<CreateDepositCommand>
{
    public CreateDepositCommandValidator()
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
