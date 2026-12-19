namespace Cibdo.Application.Payments;

public interface IPaymentQueries
{
    Task<PaymentOrderResponse?> GetForUserAsync(Guid paymentOrderId, Guid userId, CancellationToken cancellationToken = default);
}
