using Cibdo.Domain.Common;
using Cibdo.Domain.Payments;

namespace Cibdo.UnitTests.Domain.Payments;

public class PaymentOrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private static PaymentOrder NewDeposit(long amount = 5_000) =>
        PaymentOrder.CreateDeposit(Guid.CreateVersion7(), Money.Create(amount, "AZN").Value, "key-1").Value;

    [Fact]
    public void CreateWithdrawal_ValidInput_StartsPendingAndPointsToItsHold()
    {
        var holdId = Guid.CreateVersion7();

        var order = PaymentOrder.CreateWithdrawal(Guid.CreateVersion7(), Money.Create(80, "AZN").Value, "key-1", holdId).Value;

        Assert.Equal(PaymentOrderType.Withdrawal, order.Type);
        Assert.Equal(PaymentOrderStatus.Pending, order.Status);
        Assert.Equal(holdId, order.LedgerTransactionId);
    }

    [Fact]
    public void CreateWithdrawal_WithoutHold_ReturnsInvalidLedgerTransaction()
    {
        var result = PaymentOrder.CreateWithdrawal(Guid.CreateVersion7(), Money.Create(80, "AZN").Value, "key-1", Guid.Empty);

        Assert.Equal(PaymentOrderErrors.InvalidLedgerTransaction, result.Error);
    }

    [Fact]
    public void CreateDeposit_ValidInput_StartsPending()
    {
        var order = NewDeposit();

        Assert.Equal(PaymentOrderType.Deposit, order.Type);
        Assert.Equal(PaymentOrderStatus.Pending, order.Status);
        Assert.Equal(5_000, order.Amount);
        Assert.Equal("AZN", order.Currency);
        Assert.False(order.IsFinished);
    }

    [Fact]
    public void CreateDeposit_ZeroAmount_ReturnsInvalidAmount()
    {
        var result = PaymentOrder.CreateDeposit(Guid.CreateVersion7(), Money.Create(0, "AZN").Value, "key-1");

        Assert.Equal(PaymentOrderErrors.InvalidAmount, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateDeposit_EmptyIdempotencyKey_ReturnsInvalidIdempotencyKey(string key)
    {
        var result = PaymentOrder.CreateDeposit(Guid.CreateVersion7(), Money.Create(100, "AZN").Value, key);

        Assert.Equal(PaymentOrderErrors.InvalidIdempotencyKey, result.Error);
    }

    [Fact]
    public void AttachProviderReference_SameReferenceTwice_Succeeds()
    {
        var order = NewDeposit();
        order.AttachProviderReference("ref-1");

        var result = order.AttachProviderReference("ref-1");

        Assert.True(result.IsSuccess);
        Assert.Equal("ref-1", order.ProviderReference);
    }

    [Fact]
    public void AttachProviderReference_DifferentReference_ReturnsConflict()
    {
        var order = NewDeposit();
        order.AttachProviderReference("ref-1");

        var result = order.AttachProviderReference("ref-2");

        Assert.Equal(PaymentOrderErrors.ProviderReferenceAlreadySet, result.Error);
        Assert.Equal("ref-1", order.ProviderReference);
    }

    [Fact]
    public void MarkSucceeded_Pending_RecordsLedgerTransactionAndTime()
    {
        var order = NewDeposit();
        var ledgerTransactionId = Guid.CreateVersion7();

        var result = order.MarkSucceeded(ledgerTransactionId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentOrderStatus.Succeeded, order.Status);
        Assert.Equal(ledgerTransactionId, order.LedgerTransactionId);
        Assert.Equal(Now, order.CompletedAt);
    }

    [Fact]
    public void MarkFailed_Pending_RecordsFailureCode()
    {
        var order = NewDeposit();

        var result = order.MarkFailed("card_declined", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentOrderStatus.Failed, order.Status);
        Assert.Equal("card_declined", order.FailureCode);
    }

    [Fact]
    public void MarkSucceeded_AlreadyFailed_ReturnsNotPendingAndKeepsFailed()
    {
        var order = NewDeposit();
        order.MarkFailed("card_declined", Now);

        var result = order.MarkSucceeded(Guid.CreateVersion7(), Now);

        Assert.Equal(PaymentOrderErrors.NotPending, result.Error);
        Assert.Equal(PaymentOrderStatus.Failed, order.Status);
        Assert.Null(order.LedgerTransactionId);
    }

    [Fact]
    public void MarkSucceeded_Twice_ReturnsNotPending()
    {
        var order = NewDeposit();
        order.MarkSucceeded(Guid.CreateVersion7(), Now);

        var result = order.MarkSucceeded(Guid.CreateVersion7(), Now);

        Assert.Equal(PaymentOrderErrors.NotPending, result.Error);
    }
}
