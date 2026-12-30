using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

namespace Cibdo.UnitTests.Domain.Ledger;

public class TransferReversalTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly Account _sender = Account.CreateForWallet(Guid.CreateVersion7(), "AZN").Value;
    private readonly Account _recipient = Account.CreateForWallet(Guid.CreateVersion7(), "AZN").Value;
    private readonly Account _fraudLoss = Account.CreateForSystem("fraud-loss-AZN", "AZN", NormalBalance.Debit).Value;
    private readonly LedgerTransaction _transfer;

    public TransferReversalTests()
    {
        _sender.Apply(EntryDirection.Credit, MoneyOf(50));
        _transfer = LedgerTransaction.CreateTransfer(_sender, _recipient, MoneyOf(50), "key-1", Guid.CreateVersion7(), Now).Value;
    }

    private static Money MoneyOf(long amount) => Money.Create(amount, "AZN").Value;

    private void AssertBalances(long sender, long recipient, long fraudLoss)
    {
        Assert.Equal(sender, _sender.Balance);
        Assert.Equal(recipient, _recipient.Balance);
        Assert.Equal(fraudLoss, _fraudLoss.Balance);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReverseTransfer_RecipientHasTheMoney_TakesItAllFromThem(bool coverShortfall)
    {
        var result = _transfer.ReverseTransfer(_sender, _recipient, coverShortfall ? _fraudLoss : null, Now);

        Assert.True(result.IsSuccess);
        AssertBalances(sender: 50, recipient: 0, fraudLoss: 0);
        Assert.Equal(2, result.Value.Entries.Count);
        Assert.Equal(TransactionStatus.Reversed, _transfer.Status);
        Assert.Equal(TransactionType.Reversal, result.Value.Type);
        Assert.Equal(TransactionStatus.Completed, result.Value.Status);
        Assert.Equal(_transfer.Id, result.Value.ReversesTransactionId);
        Assert.Equal(50, result.Value.Amount);
        Assert.Null(result.Value.InitiatedBy);
    }

    [Fact]
    public void ReverseTransfer_MoneyPartlySpentAndCovered_SplitsTheDebit()
    {
        _recipient.Apply(EntryDirection.Debit, MoneyOf(40));

        var result = _transfer.ReverseTransfer(_sender, _recipient, _fraudLoss, Now);

        Assert.True(result.IsSuccess);
        AssertBalances(sender: 50, recipient: 0, fraudLoss: 40);
        Assert.Equal(3, result.Value.Entries.Count);
        Assert.Contains(result.Value.Entries, e => e.AccountId == _recipient.Id && e.Direction == EntryDirection.Debit && e.Amount == 10);
        Assert.Contains(result.Value.Entries, e => e.AccountId == _fraudLoss.Id && e.Direction == EntryDirection.Debit && e.Amount == 40);
        Assert.Contains(result.Value.Entries, e => e.AccountId == _sender.Id && e.Direction == EntryDirection.Credit && e.Amount == 50);
    }

    [Fact]
    public void ReverseTransfer_MoneyAllSpentAndCovered_TakesNothingFromTheRecipient()
    {
        _recipient.Apply(EntryDirection.Debit, MoneyOf(50));

        var result = _transfer.ReverseTransfer(_sender, _recipient, _fraudLoss, Now);

        Assert.True(result.IsSuccess);
        AssertBalances(sender: 50, recipient: 0, fraudLoss: 50);
        Assert.Equal(2, result.Value.Entries.Count);
    }

    [Fact]
    public void ReverseTransfer_MoneySpentAndNotCovered_ReturnsRecipientBalanceTooLowAndMovesNothing()
    {
        _recipient.Apply(EntryDirection.Debit, MoneyOf(40));

        var result = _transfer.ReverseTransfer(_sender, _recipient, fraudLossAccount: null, Now);

        Assert.Equal(LedgerErrors.RecipientBalanceTooLow, result.Error);
        AssertBalances(sender: 0, recipient: 10, fraudLoss: 0);
        Assert.Equal(TransactionStatus.Completed, _transfer.Status);
    }

    [Fact]
    public void ReverseTransfer_Twice_ReturnsAlreadyReversed()
    {
        _transfer.ReverseTransfer(_sender, _recipient, _fraudLoss, Now);

        var result = _transfer.ReverseTransfer(_sender, _recipient, _fraudLoss, Now);

        Assert.Equal(LedgerErrors.AlreadyReversed, result.Error);
        AssertBalances(sender: 50, recipient: 0, fraudLoss: 0);
    }

    [Fact]
    public void ReverseTransfer_NotATransfer_ReturnsNotReversible()
    {
        var cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;
        var deposit = LedgerTransaction.CreateDeposit(cash, _sender, MoneyOf(10), "ref-1", "order-1", Now).Value;

        var result = deposit.ReverseTransfer(_sender, _recipient, _fraudLoss, Now);

        Assert.Equal(LedgerErrors.NotReversible, result.Error);
    }

    [Fact]
    public void ReverseTransfer_AccountsSwapped_ReturnsInvalidReversalAccounts()
    {
        var result = _transfer.ReverseTransfer(_recipient, _sender, _fraudLoss, Now);

        Assert.Equal(LedgerErrors.InvalidReversalAccounts, result.Error);
        AssertBalances(sender: 0, recipient: 50, fraudLoss: 0);
    }
}
