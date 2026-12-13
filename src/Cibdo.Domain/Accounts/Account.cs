using Cibdo.Domain.Common;

namespace Cibdo.Domain.Accounts;

public sealed class Account : Entity<Guid>, IHasTimestamps
{
    public const int MaxCodeLength = 50;
    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? WalletId { get; private set; }
    public string? Code { get; private set; }
    public string Currency { get; private set; }
    public NormalBalance NormalBalance { get; private set; }
    public long Balance { get; private set; }
    public bool IsSystem => WalletId is null;
    private Account()
    {
        Currency = null!;
    }
    private Account(Guid id, Guid? walletId, string? code, string currency, NormalBalance normalBalance) : base(id)
    {
        WalletId = walletId;
        Code = code;
        Currency = currency;
        NormalBalance = normalBalance;
    }
    public static Result<Account> CreateForWallet(Guid walletId, string currency)
    {
        if (walletId == Guid.Empty)
        {
            return AccountErrors.InvalidWallet;
        }
        if (!CurrencyCodeRules.TryNormalize(currency, out var normalizedCurrency))
        {
            return AccountErrors.InvalidCurrency;
        }
        return new Account(Guid.CreateVersion7(), walletId, null, normalizedCurrency, NormalBalance.Credit);
    }
    public static Result<Account> CreateForSystem(string code, string currency, NormalBalance normalBalance)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return AccountErrors.InvalidCode;
        }
        code = code.Trim();
        if (code.Length > MaxCodeLength)
        {
            return AccountErrors.InvalidCode;
        }
        if (!CurrencyCodeRules.TryNormalize(currency, out var normalizedCurrency))
        {
            return AccountErrors.InvalidCurrency;
        }
        return new Account(Guid.CreateVersion7(), null, code, normalizedCurrency, normalBalance);
    }

    public Result CanApply(EntryDirection direction, Money amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Currency != Currency)
        {
            return AccountErrors.CurrencyMismatch;
        }

        if (amount.Amount <= 0)
        {
            return AccountErrors.InvalidAmount;
        }

        if (!Increases(direction) && Balance < amount.Amount)
        {
            return AccountErrors.InsufficientBalance;
        }

        return Result.Success();
    }

    public Result Apply(EntryDirection direction, Money amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        var check = CanApply(direction, amount);
        if (check.IsFailure)
        {
            return check;
        }

        Balance = Increases(direction)
            ? checked(Balance + amount.Amount)
            : Balance - amount.Amount;

        return Result.Success();
    }

    private bool Increases(EntryDirection direction) =>
        (direction == EntryDirection.Debit && NormalBalance == NormalBalance.Debit) ||
        (direction == EntryDirection.Credit && NormalBalance == NormalBalance.Credit);
}
