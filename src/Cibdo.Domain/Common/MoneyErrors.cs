namespace Cibdo.Domain.Common;

public static class MoneyErrors
{
    public static readonly Error NegativeAmount = Error.Validation("Money.NegativeAmount", "Amount can't be negative.");
    public static readonly Error InvalidCurrencyCode = Error.Validation("Money.InvalidCurrencyCode", "The Currency code is invalid.");
    public static readonly Error CurrencyMismatch = Error.Validation("Money.CurrencyMismatch", "Both amounts must have the same currency.");
    public static readonly Error NegativeResult = Error.Validation("Money.NegativeResult", "Result can't be negative.");
}
