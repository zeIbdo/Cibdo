namespace Cibdo.Application.Abstractions.Payments;

public sealed record PaymentWebhookPayload(string Type, PaymentWebhookData? Data);

public sealed record PaymentWebhookData(Guid PaymentOrderId, string? ProviderReference, string? FailureCode);
