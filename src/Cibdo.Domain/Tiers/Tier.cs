using System.Diagnostics.CodeAnalysis;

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
        if (!TryNormalizeName(name, out var normalizedName))
        {
            return TierErrors.InvalidName;
        }

        return new Tier(Guid.CreateVersion7(), normalizedName);
    }

    public Result Rename(string newName)
    {
        if (!TryNormalizeName(newName, out var normalizedName))
        {
            return TierErrors.InvalidName;
        }

        Name = normalizedName;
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

    private static bool TryNormalizeName(string? name, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        var candidate = name.Trim();
        if (candidate.Length > MaxNameLength)
        {
            return false;
        }

        normalized = candidate;
        return true;
    }
}
