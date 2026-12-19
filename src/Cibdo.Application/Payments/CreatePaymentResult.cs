namespace Cibdo.Application.Payments;

public sealed record CreatePaymentResult(PaymentOrderResponse Payment, bool Replayed);
