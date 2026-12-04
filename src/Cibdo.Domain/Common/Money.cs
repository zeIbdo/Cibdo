namespace Cibdo.Domain.Common;

public sealed record Money
{
    public long Amount { get; }
    public string Currency { get; }
    private Money(long amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }
    public static Result<Money> Create(long amount, string currency)
    {
        if (amount < 0)
        {
            return MoneyErrors.NegativeAmount;
        }
        if (string.IsNullOrWhiteSpace(currency))
        {
            return MoneyErrors.InvalidCurrencyCode;
        }
        currency = currency.Trim().ToUpperInvariant();
        if (!(currency.Length == 3 && currency.All(char.IsAsciiLetter)))
        {
            return MoneyErrors.InvalidCurrencyCode;
        }
        return new Money(amount, currency);
    }

    public Result<Money> Subtract(Money otherMoney)
    {
        ArgumentNullException.ThrowIfNull(otherMoney);
        if (otherMoney.Currency != Currency)
        {
            return MoneyErrors.CurrencyMismatch;
        }
        if (Amount < otherMoney.Amount)
        {
            return MoneyErrors.NegativeResult;
        }
        return new Money(Amount - otherMoney.Amount, Currency);
    }

    public Result<Money> Add(Money otherMoney)
    {
        ArgumentNullException.ThrowIfNull(otherMoney);
        if (otherMoney.Currency != Currency)
        {
            return MoneyErrors.CurrencyMismatch;
        }
        return new Money(checked( Amount + otherMoney.Amount), Currency);
    }
}
