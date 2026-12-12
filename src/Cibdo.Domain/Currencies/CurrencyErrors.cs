using Cibdo.Domain.Common;

namespace Cibdo.Domain.Currencies;

public static class CurrencyErrors
{
    public static readonly Error InvalidCode = Error.Validation("Currency.InvalidCode", "Currency code must be 3 letters.");
    public static readonly Error InvalidDecimalPlaces = Error.Validation("Currency.InvalidDecimalPlaces", "Decimal places for this currency is invalid.");
    public static readonly Error AlreadyActive = Error.Conflict("Currency.AlreadyActive", "This currency is already active.");
    public static readonly Error AlreadyInactive = Error.Conflict("Currency.AlreadyInactive", "This currency is already inactive.");
    public static readonly Error NotSupported = Error.Validation("Currency.NotSupported", "This currency is not supported.");
}
