using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Payments.ProcessWebhook;

public sealed record ProcessPaymentWebhookCommand(
    string WebhookId,
    string EventType,
    Guid PaymentOrderId,
    string? ProviderReference,
    string? FailureCode) : ICommand<Result>;
