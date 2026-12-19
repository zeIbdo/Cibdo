using Cibdo.Application.Payments;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class PaymentQueries : IPaymentQueries
{
    private readonly ApplicationDbContext _dbContext;

    public PaymentQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaymentOrderResponse?> GetForUserAsync(Guid paymentOrderId, Guid userId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.PaymentOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == paymentOrderId && o.UserId == userId, cancellationToken);

        return order is null ? null : PaymentOrderResponse.From(order);
    }
}
