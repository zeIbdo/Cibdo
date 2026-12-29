using Cibdo.Domain.Payments;

namespace Cibdo.Application.Abstractions.Payments;

public static class PaymentWebhookEventTypes
{
    public const string DepositSucceeded = "deposit.succeeded";
    public const string DepositFailed = "deposit.failed";
    public const string WithdrawalSucceeded = "withdrawal.succeeded";
    public const string WithdrawalFailed = "withdrawal.failed";

    public static bool TryGetOrderType(string eventType, out PaymentOrderType orderType)
    {
        switch (eventType)
        {
            case DepositSucceeded:
            case DepositFailed:
                orderType = PaymentOrderType.Deposit;
                return true;
            case WithdrawalSucceeded:
            case WithdrawalFailed:
                orderType = PaymentOrderType.Withdrawal;
                return true;
            default:
                orderType = default;
                return false;
        }
    }
}
