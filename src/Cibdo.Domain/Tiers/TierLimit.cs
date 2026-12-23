using Cibdo.Domain.Common;

namespace Cibdo.Domain.Tiers;

public sealed class TierLimit
{
    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    public Guid TierId { get; private set; }
    public string Currency { get; private set; }
    public long MaxPerTransfer { get; private set; }
    public long DailyMax { get; private set; }
    private TierLimit()
    {
        Currency = null!;
    }
    private TierLimit(Guid tierId, string currency, long maxPerTransfer, long dailyMax)
    {
        TierId = tierId;
        Currency = currency;
        MaxPerTransfer = maxPerTransfer;
        DailyMax = dailyMax;
    }

    internal static Result<TierLimit> Create(Guid tierId, string currency, long maxPerTransfer, long dailyMax)
    {
        if (maxPerTransfer <= 0 || dailyMax <= 0)
        {
            return TierErrors.InvalidLimitAmount;
        }
        if (maxPerTransfer > dailyMax)
        {
            return TierErrors.MaxPerTransferExceedsDailyMax;
        }
        if (!CurrencyCodeRules.TryNormalize(currency, out var normalizedCurrency))
        {
            return TierErrors.InvalidCurrency;
        }
        return new TierLimit(tierId, normalizedCurrency, maxPerTransfer, dailyMax);
    }

    internal Result Update(long maxPerTransfer, long dailyMax)
    {
        if (maxPerTransfer <= 0 || dailyMax <= 0)
        {
            return TierErrors.InvalidLimitAmount;
        }
        if (maxPerTransfer > dailyMax)
        {
            return TierErrors.MaxPerTransferExceedsDailyMax;
        }
        DailyMax = dailyMax;
        MaxPerTransfer = maxPerTransfer;
        return Result.Success();
    }
}
