using System.Threading.Channels;

using Cibdo.Application.Abstractions.Payments;

namespace Cibdo.Infrastructure.Payments.Simulated;

public sealed class SimulatedWebhookChannel
{
    private readonly Channel<PaymentWebhookPayload> _channel = Channel.CreateUnbounded<PaymentWebhookPayload>();

    public void Enqueue(PaymentWebhookPayload payload)
    {
        if (!_channel.Writer.TryWrite(payload))
        {
            throw new InvalidOperationException("The simulated webhook queue is closed.");
        }
    }

    public IAsyncEnumerable<PaymentWebhookPayload> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
