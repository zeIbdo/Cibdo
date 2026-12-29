using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;
using Cibdo.Infrastructure.Payments.Simulated;

namespace Cibdo.UnitTests.Infrastructure.Payments;

public class SimulatedPaymentProviderTests
{
    [Theory]
    [InlineData(5_000L, PaymentWebhookEventTypes.WithdrawalSucceeded, null)]
    [InlineData(5_013L, PaymentWebhookEventTypes.WithdrawalFailed, SimulatedPaymentProvider.PayoutFailureCode)]
    public async Task RequestPayout_AmountEndingIn13Fails_OthersSucceed(long amount, string expectedEvent, string? expectedFailureCode)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var channel = new SimulatedWebhookChannel();
        var provider = new SimulatedPaymentProvider(channel);
        var paymentOrderId = Guid.CreateVersion7();

        var reference = await provider.RequestPayoutAsync(paymentOrderId, Money.Create(amount, "AZN").Value, cancellationToken);

        await using var events = channel.ReadAllAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        Assert.True(await events.MoveNextAsync());
        var webhook = events.Current;
        Assert.Equal(expectedEvent, webhook.Type);
        Assert.Equal(new PaymentWebhookData(paymentOrderId, reference, expectedFailureCode), webhook.Data);
    }

    [Theory]
    [InlineData(5_000L, PaymentWebhookEventTypes.DepositSucceeded)]
    [InlineData(5_013L, PaymentWebhookEventTypes.DepositFailed)]
    [InlineData(13L, PaymentWebhookEventTypes.DepositFailed)]
    [InlineData(5_113L, PaymentWebhookEventTypes.DepositFailed)]
    [InlineData(5_131L, PaymentWebhookEventTypes.DepositSucceeded)]
    public async Task RequestDeposit_AmountEndingIn13Fails_OthersSucceed(long amount, string expectedEvent)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var queue = new SimulatedWebhookChannel();
        var provider = new SimulatedPaymentProvider(queue);
        var paymentOrderId = Guid.CreateVersion7();

        var reference = await provider.RequestDepositAsync(paymentOrderId, Money.Create(amount, "AZN").Value, cancellationToken);

        await using var events = queue.ReadAllAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        Assert.True(await events.MoveNextAsync());
        var webhook = events.Current;
        Assert.Equal(expectedEvent, webhook.Type);
        Assert.NotNull(webhook.Data);
        Assert.Equal(paymentOrderId, webhook.Data.PaymentOrderId);
        Assert.Equal(reference, webhook.Data.ProviderReference);
    }
}
