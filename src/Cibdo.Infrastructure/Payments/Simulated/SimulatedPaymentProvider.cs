using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;

namespace Cibdo.Infrastructure.Payments.Simulated;

public sealed class SimulatedPaymentProvider : IPaymentProvider
{
    public const long FailingAmountEnding = 13;
    public const string DeclinedFailureCode = "card_declined";
    public const string PayoutFailureCode = "payout_rejected";

    private readonly SimulatedWebhookChannel _channel;

    public SimulatedPaymentProvider(SimulatedWebhookChannel channel)
    {
        _channel = channel;
    }

    public Task<string> RequestDepositAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return Task.FromResult(Simulate(
            paymentOrderId,
            amount,
            PaymentWebhookEventTypes.DepositSucceeded,
            PaymentWebhookEventTypes.DepositFailed,
            DeclinedFailureCode));
    }

    public Task<string> RequestPayoutAsync(Guid paymentOrderId, Money amount, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return Task.FromResult(Simulate(
            paymentOrderId,
            amount,
            PaymentWebhookEventTypes.WithdrawalSucceeded,
            PaymentWebhookEventTypes.WithdrawalFailed,
            PayoutFailureCode));
    }

    private string Simulate(Guid paymentOrderId, Money amount, string succeededEvent, string failedEvent, string failureCode)
    {
        var providerReference = $"sim_{Guid.NewGuid():N}";
        var succeeds = amount.Amount % 100 != FailingAmountEnding;

        _channel.Enqueue(new PaymentWebhookPayload(
            succeeds ? succeededEvent : failedEvent,
            new PaymentWebhookData(paymentOrderId, providerReference, succeeds ? null : failureCode)));

        return providerReference;
    }
}
