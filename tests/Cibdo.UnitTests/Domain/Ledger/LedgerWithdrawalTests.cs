using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

namespace Cibdo.UnitTests.Domain.Ledger;

public class LedgerWithdrawalTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    private readonly Account _wallet = Account.CreateForWallet(Guid.CreateVersion7(), "AZN").Value;
    private readonly Account _cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;

    public LedgerWithdrawalTests()
    {
        LedgerTransaction.CreateDeposit(_cash, _wallet, MoneyOf(100), "ref-1", "order-1", Now);
    }

    private static Money MoneyOf(long amount) => Money.Create(amount, "AZN").Value;

    private Result<LedgerTransaction> Withdraw(long amount) =>
        LedgerTransaction.CreateWithdrawal(_wallet, _cash, MoneyOf(amount), "key-1", UserId);

    private void AssertBalances(long expected)
    {
        Assert.Equal(expected, _wallet.Balance);
        Assert.Equal(expected, _cash.Balance);
    }

    [Fact]
    public void CreateWithdrawal_ValidInput_TakesTheMoneyAndStaysPending()
    {
        var result = Withdraw(80);

        Assert.True(result.IsSuccess);
        AssertBalances(20);
        Assert.Equal(TransactionType.Withdrawal, result.Value.Type);
        Assert.Equal(TransactionStatus.Pending, result.Value.Status);
        Assert.Equal(UserId, result.Value.InitiatedBy);
        Assert.Null(result.Value.CompletedAt);
        Assert.Contains(result.Value.Entries, e => e.AccountId == _wallet.Id && e.Direction == EntryDirection.Debit && e.Amount == 80);
        Assert.Contains(result.Value.Entries, e => e.AccountId == _cash.Id && e.Direction == EntryDirection.Credit && e.Amount == 80);
    }

    [Fact]
    public void CreateWithdrawal_MoreThanBalance_ReturnsInsufficientBalanceAndMovesNothing()
    {
        var result = Withdraw(101);

        Assert.Equal(AccountErrors.InsufficientBalance, result.Error);
        AssertBalances(100);
    }

    [Fact]
    public void CreateWithdrawal_AccountsSwapped_ReturnsInvalidWithdrawalAccounts()
    {
        var result = LedgerTransaction.CreateWithdrawal(_cash, _wallet, MoneyOf(80), "key-1", UserId);

        Assert.Equal(LedgerErrors.InvalidWithdrawalAccounts, result.Error);
        AssertBalances(100);
    }

    [Fact]
    public void Complete_Pending_ChangesOnlyTheStatus()
    {
        var withdrawal = Withdraw(80).Value;

        var result = withdrawal.Complete(Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransactionStatus.Completed, withdrawal.Status);
        Assert.Equal(Now, withdrawal.CompletedAt);
        AssertBalances(20);
    }

    [Fact]
    public void Complete_Twice_ReturnsNotPending()
    {
        var withdrawal = Withdraw(80).Value;
        withdrawal.Complete(Now);

        var result = withdrawal.Complete(Now.AddMinutes(1));

        Assert.Equal(LedgerErrors.NotPending, result.Error);
        Assert.Equal(Now, withdrawal.CompletedAt);
    }

    [Fact]
    public void ReverseWithdrawal_Pending_ReturnsTheMoneyWithOppositeEntries()
    {
        var withdrawal = Withdraw(80).Value;

        var result = withdrawal.ReverseWithdrawal(_wallet, _cash, Now);

        Assert.True(result.IsSuccess);
        AssertBalances(100);
        Assert.Equal(TransactionStatus.Reversed, withdrawal.Status);
        Assert.Equal(2, withdrawal.Entries.Count);

        var reversal = result.Value;
        Assert.Equal(TransactionType.Reversal, reversal.Type);
        Assert.Equal(TransactionStatus.Completed, reversal.Status);
        Assert.Equal(withdrawal.Id, reversal.ReversesTransactionId);
        Assert.Equal(withdrawal.Id.ToString(), reversal.IdempotencyKey);
        Assert.Equal(80, reversal.Amount);
        Assert.Equal(Now, reversal.CompletedAt);
        Assert.Null(reversal.InitiatedBy);
        Assert.Equal(2, reversal.Entries.Count);
        Assert.Contains(reversal.Entries, e => e.AccountId == _cash.Id && e.Direction == EntryDirection.Debit && e.Amount == 80);
        Assert.Contains(reversal.Entries, e => e.AccountId == _wallet.Id && e.Direction == EntryDirection.Credit && e.Amount == 80);
    }

    [Fact]
    public void ReverseWithdrawal_Twice_ReturnsNotPendingAndPaysBackOnce()
    {
        var withdrawal = Withdraw(80).Value;
        withdrawal.ReverseWithdrawal(_wallet, _cash, Now);

        var result = withdrawal.ReverseWithdrawal(_wallet, _cash, Now);

        Assert.Equal(LedgerErrors.NotPending, result.Error);
        AssertBalances(100);
    }

    [Fact]
    public void ReverseWithdrawal_AlreadyCompleted_ReturnsNotPendingAndMovesNothing()
    {
        var withdrawal = Withdraw(80).Value;
        withdrawal.Complete(Now);

        var result = withdrawal.ReverseWithdrawal(_wallet, _cash, Now);

        Assert.Equal(LedgerErrors.NotPending, result.Error);
        AssertBalances(20);
    }

    [Fact]
    public void ReverseWithdrawal_IntoAnotherWallet_ReturnsInvalidReversalAccountsAndMovesNothing()
    {
        var withdrawal = Withdraw(80).Value;
        var stranger = Account.CreateForWallet(Guid.CreateVersion7(), "AZN").Value;

        var result = withdrawal.ReverseWithdrawal(stranger, _cash, Now);

        Assert.Equal(LedgerErrors.InvalidReversalAccounts, result.Error);
        Assert.Equal(0, stranger.Balance);
        AssertBalances(20);
        Assert.Equal(TransactionStatus.Pending, withdrawal.Status);
    }
}
