using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;

namespace Cibdo.UnitTests.Domain.Accounts;

public class AccountTests
{
    private static readonly Guid WalletId = Guid.CreateVersion7();

    private static Money Azn(long amount) => Money.Create(amount, "AZN").Value;

    private static Account CreateWalletAccount(long startingBalance = 0)
    {
        var account = Account.CreateForWallet(WalletId, "AZN").Value;
        if (startingBalance > 0)
        {
            account.Apply(EntryDirection.Credit, Azn(startingBalance));
        }

        return account;
    }

    private static Account CreateCashAccount(long startingBalance = 0)
    {
        var account = Account.CreateForSystem("cash-AZN", "AZN", NormalBalance.Debit).Value;
        if (startingBalance > 0)
        {
            account.Apply(EntryDirection.Debit, Azn(startingBalance));
        }

        return account;
    }

    [Fact]
    public void CreateForWallet_ValidInput_ReturnsCreditNormalAccountWithZeroBalance()
    {
        var result = Account.CreateForWallet(WalletId, " azn ");

        Assert.True(result.IsSuccess);
        var account = result.Value;
        Assert.NotEqual(Guid.Empty, account.Id);
        Assert.Equal(WalletId, account.WalletId);
        Assert.Null(account.Code);
        Assert.Equal("AZN", account.Currency);
        Assert.Equal(NormalBalance.Credit, account.NormalBalance);
        Assert.Equal(0, account.Balance);
        Assert.False(account.IsSystem);
    }

    [Fact]
    public void CreateForWallet_EmptyWalletId_ReturnsInvalidWalletError()
    {
        var result = Account.CreateForWallet(Guid.Empty, "AZN");

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidWallet, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("AZ")]
    [InlineData("A1N")]
    public void CreateForWallet_InvalidCurrency_ReturnsInvalidCurrencyError(string? currency)
    {
        var result = Account.CreateForWallet(WalletId, currency!);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidCurrency, result.Error);
    }

    [Fact]
    public void CreateForSystem_ValidInput_ReturnsSystemAccount()
    {
        var result = Account.CreateForSystem("  cash-AZN ", "azn", NormalBalance.Debit);

        Assert.True(result.IsSuccess);
        var account = result.Value;
        Assert.Null(account.WalletId);
        Assert.Equal("cash-AZN", account.Code);
        Assert.Equal("AZN", account.Currency);
        Assert.Equal(NormalBalance.Debit, account.NormalBalance);
        Assert.Equal(0, account.Balance);
        Assert.True(account.IsSystem);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateForSystem_EmptyCode_ReturnsInvalidCodeError(string? code)
    {
        var result = Account.CreateForSystem(code!, "AZN", NormalBalance.Debit);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidCode, result.Error);
    }

    [Fact]
    public void CreateForSystem_CodeOverMaxLength_ReturnsInvalidCodeError()
    {
        var code = new string('a', Account.MaxCodeLength + 1);

        var result = Account.CreateForSystem(code, "AZN", NormalBalance.Debit);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidCode, result.Error);
    }

    [Fact]
    public void CreateForSystem_InvalidCurrency_ReturnsInvalidCurrencyError()
    {
        var result = Account.CreateForSystem("cash-AZN", "AZ", NormalBalance.Debit);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidCurrency, result.Error);
    }

    [Fact]
    public void Apply_CreditOnCreditNormalAccount_IncreasesBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.Apply(EntryDirection.Credit, Azn(50));

        Assert.True(result.IsSuccess);
        Assert.Equal(150, account.Balance);
    }

    [Fact]
    public void Apply_DebitOnCreditNormalAccount_DecreasesBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.Apply(EntryDirection.Debit, Azn(30));

        Assert.True(result.IsSuccess);
        Assert.Equal(70, account.Balance);
    }

    [Fact]
    public void Apply_DebitOnDebitNormalAccount_IncreasesBalance()
    {
        var account = CreateCashAccount(100);

        var result = account.Apply(EntryDirection.Debit, Azn(50));

        Assert.True(result.IsSuccess);
        Assert.Equal(150, account.Balance);
    }

    [Fact]
    public void Apply_CreditOnDebitNormalAccount_DecreasesBalance()
    {
        var account = CreateCashAccount(100);

        var result = account.Apply(EntryDirection.Credit, Azn(30));

        Assert.True(result.IsSuccess);
        Assert.Equal(70, account.Balance);
    }

    [Fact]
    public void Apply_DecreaseToExactlyZero_Succeeds()
    {
        var account = CreateWalletAccount(100);

        var result = account.Apply(EntryDirection.Debit, Azn(100));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, account.Balance);
    }

    [Fact]
    public void Apply_DecreaseBelowZero_ReturnsInsufficientBalanceAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.Apply(EntryDirection.Debit, Azn(101));

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InsufficientBalance, result.Error);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void Apply_ZeroAmount_ReturnsInvalidAmountAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.Apply(EntryDirection.Credit, Azn(0));

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InvalidAmount, result.Error);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void Apply_DifferentCurrency_ReturnsCurrencyMismatchAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);
        var usd = Money.Create(50, "USD").Value;

        var result = account.Apply(EntryDirection.Credit, usd);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.CurrencyMismatch, result.Error);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void CanApply_DebitMoreThanBalance_ReturnsInsufficientBalanceAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.CanApply(EntryDirection.Debit, Azn(101));

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.InsufficientBalance, result.Error);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void CanApply_ValidDebit_ReturnsSuccessAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.CanApply(EntryDirection.Debit, Azn(40));

        Assert.True(result.IsSuccess);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void CanApply_ValidCredit_ReturnsSuccessAndKeepsBalance()
    {
        var account = CreateWalletAccount(100);

        var result = account.CanApply(EntryDirection.Credit, Azn(40));

        Assert.True(result.IsSuccess);
        Assert.Equal(100, account.Balance);
    }

    [Fact]
    public void Apply_NullAmount_Throws()
    {
        var account = CreateWalletAccount(100);

        Assert.Throws<ArgumentNullException>(() => account.Apply(EntryDirection.Credit, null!));
    }

    [Fact]
    public void Apply_IncreaseOverflowsLong_Throws()
    {
        var account = CreateWalletAccount(long.MaxValue);

        Assert.Throws<OverflowException>(() => account.Apply(EntryDirection.Credit, Azn(1)));
    }

    [Fact]
    public void Apply_DepositThenTransfer_BooksStayBalanced()
    {
        var cash = CreateCashAccount();
        var ali = CreateWalletAccount();
        var vusal = Account.CreateForWallet(Guid.CreateVersion7(), "AZN").Value;

        cash.Apply(EntryDirection.Debit, Azn(100));
        ali.Apply(EntryDirection.Credit, Azn(100));

        ali.Apply(EntryDirection.Debit, Azn(30));
        vusal.Apply(EntryDirection.Credit, Azn(30));

        Assert.Equal(100, cash.Balance);
        Assert.Equal(70, ali.Balance);
        Assert.Equal(30, vusal.Balance);
        Assert.Equal(cash.Balance, ali.Balance + vusal.Balance);
    }
}
