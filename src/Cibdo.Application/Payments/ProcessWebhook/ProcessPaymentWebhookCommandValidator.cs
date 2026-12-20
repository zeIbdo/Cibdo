using Cibdo.Domain.Payments;

using FluentValidation;

namespace Cibdo.Application.Payments.ProcessWebhook;

public sealed class ProcessPaymentWebhookCommandValidator : AbstractValidator<ProcessPaymentWebhookCommand>
{
    public const int MaxWebhookIdLength = 100;

    public ProcessPaymentWebhookCommandValidator()
    {
        RuleFor(c => c.WebhookId)
            .NotEmpty()
            .MaximumLength(MaxWebhookIdLength);

        RuleFor(c => c.EventType)
            .NotEmpty();

        RuleFor(c => c.PaymentOrderId)
            .NotEmpty();

        RuleFor(c => c.ProviderReference)
            .MaximumLength(PaymentOrder.MaxProviderReferenceLength);

        RuleFor(c => c.FailureCode)
            .MaximumLength(PaymentOrder.MaxFailureCodeLength);
    }
}
