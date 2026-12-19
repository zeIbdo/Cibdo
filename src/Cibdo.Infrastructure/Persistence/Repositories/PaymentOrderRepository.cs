using Cibdo.Domain.Payments;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class PaymentOrderRepository : IPaymentOrderRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PaymentOrderRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PaymentOrder?> GetByIdempotencyKeyAsync(Guid userId, string idempotencyKey, CancellationToken cancellationToken = default) =>
        _dbContext.PaymentOrders.FirstOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<PaymentOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orders = await _dbContext.PaymentOrders
            .FromSql($"SELECT * FROM payment_orders WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return orders.SingleOrDefault();
    }

    public void Add(PaymentOrder paymentOrder) => _dbContext.PaymentOrders.Add(paymentOrder);
}
