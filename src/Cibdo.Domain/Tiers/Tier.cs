using Cibdo.Domain.Common;

namespace Cibdo.Domain.Tiers;

public sealed class Tier : Entity<Guid>
{
    public const int MaxNameLength = 50;
    public string Name { get; private set; }
    private readonly List<TierLimit> _limits = [];
    public IReadOnlyCollection<TierLimit> Limits => _limits.AsReadOnly();
    private Tier()
    {
        Name = null!;
    }
    private Tier(Guid id, string name) : base(id)
    {
        Name = name;
    }
    public static Result<Tier> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return TierErrors.InvalidName;
        }
        name = name.Trim();
        if (name.Length > MaxNameLength)
        {
            return TierErrors.InvalidName;
        }
        return new Tier(Guid.CreateVersion7(), name);
    }
    public Result Rename(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return TierErrors.InvalidName;
        }
        newName = newName.Trim();
        if (newName.Length > MaxNameLength)
        {
            return TierErrors.InvalidName;
        }
        Name = newName;
        return Result.Success();
    }
    public Result SetLimit(string currency, long maxPerTransfer, long dailyMax)
    {
        if (!CurrencyCodeRules.TryNormalize(currency, out var normalizedCurrency))
        {
            return TierErrors.InvalidCurrency;
        }
        var existingLimit = Limits.FirstOrDefault(l => l.Currency == normalizedCurrency);
        if (existingLimit == null)
        {
            var createResult = TierLimit.Create(Id, normalizedCurrency, maxPerTransfer, dailyMax);
            if (createResult.IsFailure)
            {
                return Result.Failure(createResult.Error);
            }
                _limits.Add(createResult.Value);
                return Result.Success();
        }
        return existingLimit.Update(maxPerTransfer, dailyMax);
    }

    public TierLimit? GetLimit(string currency)
    {
        if (!CurrencyCodeRules.TryNormalize(currency, out var normalizedCurrency))
        {
            return null;
        }
        var existingLimit = Limits.FirstOrDefault(x=>x.Currency == normalizedCurrency);
        return existingLimit;
    }
}
