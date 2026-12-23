using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;

namespace Cibdo.Infrastructure.Payments.Simulated;

public sealed class SimulatedPaymentProvider : IPaymentProvider
{
    public const long FailingAmountEnding = 13;
    public const string DeclinedFailureCode = "card_declined";

    private readonly SimulatedWebhookChannel _channel;

    public SimulatedPaymentProvider(SimulatedWebhookChannel channel)
    {
        _channel = channel;
    }

    public Task<string> RequestDepositAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(amount);

        var providerReference = $"sim_{Guid.NewGuid():N}";
        var succeeds = amount.Amount % 100 != FailingAmountEnding;

        _channel.Enqueue(new PaymentWebhookPayload(
            succeeds ? PaymentWebhookEventTypes.DepositSucceeded : PaymentWebhookEventTypes.DepositFailed,
            new PaymentWebhookData(paymentOrderId, providerReference, succeeds ? null : DeclinedFailureCode)));

        return Task.FromResult(providerReference);
    }

    public Task<string> RequestPayoutAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return Task.FromResult($"sim_{Guid.NewGuid():N}");
    }
}
