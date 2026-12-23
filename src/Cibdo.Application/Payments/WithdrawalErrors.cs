using Cibdo.Domain.Common;

namespace Cibdo.Application.Payments;

public static class WithdrawalErrors
{
    public static readonly Error NoSourceAccount = Error.Conflict(
        "Withdrawal.NoSourceAccount",
        "You don't have an account in this currency.");

    public static readonly Error AboveMaxPerWithdrawal = Error.Conflict(
        "Withdrawal.AboveMaxPerWithdrawal",
        "The amount is above your limit for a single withdrawal.");

    public static readonly Error DailyLimitExceeded = Error.Conflict(
        "Withdrawal.DailyLimitExceeded",
        "This withdrawal would go over your limit for the last 24 hours.");
}
