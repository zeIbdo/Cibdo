using System.Collections.Concurrent;

using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed class FakePaymentProvider : IPaymentProvider
{
    private readonly ConcurrentDictionary<Guid, Money> _deposits = new();
    private readonly ConcurrentDictionary<Guid, Money> _payouts = new();

    public static string ReferenceFor(Guid paymentOrderId) => $"fake_{paymentOrderId:N}";

    public Task<string> RequestDepositAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        _deposits[paymentOrderId] = amount;
        return Task.FromResult(ReferenceFor(paymentOrderId));
    }

    public Task<string> RequestPayoutAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        _payouts[paymentOrderId] = amount;
        return Task.FromResult(ReferenceFor(paymentOrderId));
    }

    public bool WasAskedToPayOut(Guid paymentOrderId) => _payouts.ContainsKey(paymentOrderId);

    public bool WasAskedFor(Guid paymentOrderId) => _deposits.ContainsKey(paymentOrderId);
}
