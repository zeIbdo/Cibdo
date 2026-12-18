namespace Cibdo.Domain.Payments;

public interface IPaymentOrderRepository
{
    Task<PaymentOrder?> GetByIdempotencyKeyAsync(Guid userId, string idempotencyKey, CancellationToken cancellationToken = default);

    Task<PaymentOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(PaymentOrder paymentOrder);
}
