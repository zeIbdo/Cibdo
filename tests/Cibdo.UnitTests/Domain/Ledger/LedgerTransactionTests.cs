using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

namespace Cibdo.UnitTests.Domain.Ledger;

public class LedgerTransactionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private const string IdempotencyKey = "key-1";

    private static Money MoneyOf(long amount, string currency = "AZN") =>
        Money.Create(amount, currency).Value;

    private static Account CreateWalletAccount(long balance, string currency = "AZN")
    {
        var account = Account.CreateForWallet(Guid.CreateVersion7(), currency).Value;
        if (balance > 0)
        {
            account.Apply(EntryDirection.Credit, MoneyOf(balance, currency));
        }

        return account;
    }

    private static Result<LedgerTransaction> Transfer(Account from, Account to, long amount) =>
        LedgerTransaction.CreateTransfer(from, to, MoneyOf(amount), IdempotencyKey, UserId, Now);

    [Fact]
    public void CreateDeposit_ValidInput_RaisesCashAndWalletBalancesByTheSameAmount()
    {
        var cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;
        var wallet = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateDeposit(cash, wallet, MoneyOf(500), "ref-1", "order-1", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(500, cash.Balance);
        Assert.Equal(500, wallet.Balance);
        Assert.Equal(TransactionType.Deposit, result.Value.Type);
        Assert.Equal("ref-1", result.Value.ProviderReference);
        Assert.Null(result.Value.InitiatedBy);
        Assert.Equal(2, result.Value.Entries.Count);
    }

    [Fact]
    public void CreateDeposit_FromAWalletAccount_ReturnsInvalidDepositAccountsAndMovesNothing()
    {
        var notCash = CreateWalletAccount(100);
        var wallet = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateDeposit(notCash, wallet, MoneyOf(50), "ref-1", "order-1", Now);

        Assert.Equal(LedgerErrors.InvalidDepositAccounts, result.Error);
        Assert.Equal(100, notCash.Balance);
        Assert.Equal(0, wallet.Balance);
    }

    [Fact]
    public void CreateDeposit_EmptyProviderReference_ReturnsInvalidProviderReference()
    {
        var cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;
        var wallet = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateDeposit(cash, wallet, MoneyOf(50), " ", "order-1", Now);

        Assert.Equal(LedgerErrors.InvalidProviderReference, result.Error);
    }

    [Fact]
    public void CreateTransfer_WithNote_StoresTrimmedNote()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), IdempotencyKey, UserId, Now, "  for dinner  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("for dinner", result.Value.Note);
    }

    [Fact]
    public void CreateTransfer_WhitespaceNote_StoresNoNote()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), IdempotencyKey, UserId, Now, "   ");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Note);
    }

    [Fact]
    public void CreateTransfer_NoteOverMaxLength_ReturnsInvalidNoteAndMovesNothing()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);
        var note = new string('n', LedgerTransaction.MaxNoteLength + 1);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), IdempotencyKey, UserId, Now, note);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidNote, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Fact]
    public void CreateTransfer_ValidInput_MovesMoney()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = Transfer(from, to, 30);

        Assert.True(result.IsSuccess);
        Assert.Equal(70, from.Balance);
        Assert.Equal(30, to.Balance);
    }

    [Fact]
    public void CreateTransfer_ValidInput_ReturnsCompletedTransfer()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var transaction = Transfer(from, to, 30).Value;

        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.Equal(TransactionType.Transfer, transaction.Type);
        Assert.Equal(TransactionStatus.Completed, transaction.Status);
        Assert.Equal("AZN", transaction.Currency);
        Assert.Equal(30, transaction.Amount);
        Assert.Equal(IdempotencyKey, transaction.IdempotencyKey);
        Assert.Equal(UserId, transaction.InitiatedBy);
        Assert.Equal(Now, transaction.CompletedAt);
        Assert.Null(transaction.ProviderReference);
        Assert.Null(transaction.ReversesTransactionId);
        Assert.Null(transaction.FailureCode);
    }

    [Fact]
    public void CreateTransfer_ValidInput_CreatesTwoBalancedEntries()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var transaction = Transfer(from, to, 30).Value;

        Assert.Equal(2, transaction.Entries.Count);

        var debit = Assert.Single(transaction.Entries, e => e.Direction == EntryDirection.Debit);
        Assert.Equal(from.Id, debit.AccountId);
        Assert.Equal(30, debit.Amount);
        Assert.Equal(transaction.Id, debit.TransactionId);

        var credit = Assert.Single(transaction.Entries, e => e.Direction == EntryDirection.Credit);
        Assert.Equal(to.Id, credit.AccountId);
        Assert.Equal(30, credit.Amount);
        Assert.Equal(transaction.Id, credit.TransactionId);
    }

    [Fact]
    public void CreateTransfer_EntireBalance_LeavesSenderAtZero()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = Transfer(from, to, 100);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, from.Balance);
        Assert.Equal(100, to.Balance);
    }

    [Fact]
    public void CreateTransfer_InsufficientBalance_ChangesNothing()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = Transfer(from, to, 101);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InsufficientBalance, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Fact]
    public void CreateTransfer_ZeroAmount_ReturnsInvalidAmountError()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = Transfer(from, to, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidAmount, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTransfer_EmptyIdempotencyKey_ReturnsInvalidIdempotencyKeyError(string key)
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), key, UserId, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidIdempotencyKey, result.Error);
        Assert.Equal(100, from.Balance);
    }

    [Fact]
    public void CreateTransfer_IdempotencyKeyOverMaxLength_ReturnsInvalidIdempotencyKeyError()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);
        var key = new string('k', LedgerTransaction.MaxIdempotencyKeyLength + 1);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), key, UserId, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidIdempotencyKey, result.Error);
    }

    [Fact]
    public void CreateTransfer_EmptyInitiator_ReturnsInvalidInitiatorError()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30), IdempotencyKey, Guid.Empty, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidInitiator, result.Error);
        Assert.Equal(100, from.Balance);
    }

    [Fact]
    public void CreateTransfer_SameAccount_ReturnsSameAccountError()
    {
        var account = CreateWalletAccount(100);

        var result = Transfer(account, account, 30);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.SameAccount, result.Error);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void CreateTransfer_FromSystemAccount_ReturnsSystemAccountNotAllowedError()
    {
        var cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;
        cash.Apply(EntryDirection.Debit, MoneyOf(100));
        var to = CreateWalletAccount(0);

        var result = Transfer(cash, to, 30);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.SystemAccountNotAllowed, result.Error);
        Assert.Equal(100, cash.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Fact]
    public void CreateTransfer_ToSystemAccount_ReturnsSystemAccountNotAllowedError()
    {
        var from = CreateWalletAccount(100);
        var cash = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;

        var result = Transfer(from, cash, 30);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.SystemAccountNotAllowed, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, cash.Balance);
    }

    [Fact]
    public void CreateTransfer_DifferentCurrencies_ReturnsCurrencyMismatchError()
    {
        var from = CreateWalletAccount(100, "AZN");
        var to = CreateWalletAccount(0, "USD");

        var result = Transfer(from, to, 30);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.CurrencyMismatch, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Fact]
    public void CreateTransfer_AmountInOtherCurrency_ReturnsCurrencyMismatchError()
    {
        var from = CreateWalletAccount(100);
        var to = CreateWalletAccount(0);

        var result = LedgerTransaction.CreateTransfer(from, to, MoneyOf(30, "USD"), IdempotencyKey, UserId, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.CurrencyMismatch, result.Error);
        Assert.Equal(100, from.Balance);
        Assert.Equal(0, to.Balance);
    }

    [Fact]
    public void CreateTransfer_NullAccount_Throws()
    {
        var to = CreateWalletAccount(0);

        Assert.Throws<ArgumentNullException>(() => Transfer(null!, to, 30));
        Assert.Throws<ArgumentNullException>(() => Transfer(to, null!, 30));
        Assert.Throws<ArgumentNullException>(() =>
            LedgerTransaction.CreateTransfer(to, to, null!, IdempotencyKey, UserId, Now));
    }

    [Fact]
    public void CreateTransfer_SeveralTransfers_TotalMoneyStaysTheSame()
    {
        var ali = CreateWalletAccount(100);
        var vusal = CreateWalletAccount(50);
        var leyla = CreateWalletAccount(0);

        Transfer(ali, vusal, 40);
        Transfer(vusal, leyla, 70);
        Transfer(leyla, ali, 20);

        Assert.Equal(80, ali.Balance);
        Assert.Equal(20, vusal.Balance);
        Assert.Equal(50, leyla.Balance);
        Assert.Equal(150, ali.Balance + vusal.Balance + leyla.Balance);
    }
}
