using Cibdo.Domain.Common;

namespace Cibdo.Application.Payments;

public static class PaymentErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Payment.NotFound",
        "The payment was not found.");

    public static readonly Error InvalidWebhookPayload = Error.Validation(
        "Payment.InvalidWebhookPayload",
        "The webhook body is not a valid payment event.");

    public static readonly Error EventDoesNotMatchOrder = Error.Validation(
        "Payment.EventDoesNotMatchOrder",
        "The webhook event does not match the payment order it points to.");
}
