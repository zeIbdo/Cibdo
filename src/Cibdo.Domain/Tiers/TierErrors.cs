using Cibdo.Domain.Common;

namespace Cibdo.Domain.Tiers;

public static class TierErrors
{
    public static readonly Error NotFound = Error.NotFound("Tier.NotFound", "There is no tier with this name.");
    public static readonly Error InvalidName = Error.Validation("Tier.InvalidName", "Tier name is not valid.");
    public static readonly Error InvalidLimitAmount = Error.Validation("Tier.InvalidLimitAmount", "Tier limit amount is not valid.");
    public static readonly Error MaxPerTransferExceedsDailyMax = Error.Validation("Tier.MaxPerTransferExceedsDailyMax", "Max per transfer can't exceed the daily max.");
    public static readonly Error InvalidCurrency = Error.Validation("Tier.InvalidCurrency", "Currency is not valid.");
}
