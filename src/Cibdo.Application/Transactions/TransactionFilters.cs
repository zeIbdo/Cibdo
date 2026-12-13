using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

namespace Cibdo.Application.Transactions;

public static class TransactionFilters
{
    public const string In = "in";
    public const string Out = "out";

    public static bool TryParseDirection(string? value, out EntryDirection direction)
    {
        if (string.Equals(value, In, StringComparison.OrdinalIgnoreCase))
        {
            direction = EntryDirection.Credit;
            return true;
        }

        if (string.Equals(value, Out, StringComparison.OrdinalIgnoreCase))
        {
            direction = EntryDirection.Debit;
            return true;
        }

        direction = default;
        return false;
    }

    public static bool TryParseType(string? value, out TransactionType type)
    {
        foreach (var candidate in Enum.GetValues<TransactionType>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                type = candidate;
                return true;
            }
        }

        type = default;
        return false;
    }
}
