using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;

namespace Cibdo.Infrastructure.Payments.Simulated;

public sealed class SimulatedPaymentProvider : IPaymentProvider
{
    public Task<string> RequestDepositAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return Task.FromResult($"sim_{Guid.NewGuid():N}");
    }
}
