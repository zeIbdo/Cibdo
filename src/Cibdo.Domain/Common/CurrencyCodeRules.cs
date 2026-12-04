using System.Diagnostics.CodeAnalysis;

namespace Cibdo.Domain.Common;

public static class CurrencyCodeRules
{
    public static bool TryNormalize(string? code, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (code is null)
        {
            return false;
        }
        var candidate = code.Trim().ToUpperInvariant();

        if (candidate.Length != 3 || !candidate.All(char.IsAsciiLetter))
        {
            return false;
        }

        normalized = candidate;
        return true;
    }
}
