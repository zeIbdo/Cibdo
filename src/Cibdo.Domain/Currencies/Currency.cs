using Cibdo.Domain.Common;

namespace Cibdo.Domain.Currencies;

public sealed class Currency : Entity<string>
{
    public string Code { get => Id; }
    public short DecimalPlaces { get; private set; }
    public bool IsActive { get; private set; }
    private Currency()
    {
        
    }
    private Currency(string code,short decimalPlaces):base(code)
    {
        DecimalPlaces = decimalPlaces;
        IsActive = true;
    }
    public static Result<Currency> Create(string code, short decimalPlaces)
    {
        if (!CurrencyCodeRules.TryNormalize(code, out var normalizedCode))
        {
            return CurrencyErrors.InvalidCode;
        }
        if(decimalPlaces<0 || decimalPlaces > 4)
        {
            return CurrencyErrors.InvalidDecimalPlaces;
        }
        var currency = new Currency(normalizedCode,decimalPlaces);
        return currency;
    }
    public Result Activate()
    {
        if (IsActive)
        {
            return CurrencyErrors.AlreadyActive;
        }
        IsActive = true;
        return Result.Success();
    }
    public Result Deactivate()
    {
        if (!IsActive)
        {
            return CurrencyErrors.AlreadyInactive;
        }
        IsActive = false;
        return Result.Success();
    }
}
