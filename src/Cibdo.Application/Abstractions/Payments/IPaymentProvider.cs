using Cibdo.Domain.Common;

namespace Cibdo.Application.Abstractions.Payments;

public interface IPaymentProvider
{
    Task<string> RequestDepositAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default);
}
