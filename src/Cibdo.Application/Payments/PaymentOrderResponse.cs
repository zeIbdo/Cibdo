using Cibdo.Domain.Payments;

namespace Cibdo.Application.Payments;

public sealed record PaymentOrderResponse(
    Guid Id,
    string Type,
    string Status,
    string Currency,
    long Amount,
    string? FailureCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt)
{
    public static PaymentOrderResponse From(PaymentOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return new PaymentOrderResponse(
            order.Id,
            order.Type.ToString(),
            order.Status.ToString(),
            order.Currency,
            order.Amount,
            order.FailureCode,
            order.CreatedAt,
            order.CompletedAt);
    }
}
