using Cibdo.Domain.Payments;

namespace Cibdo.Application.Abstractions.Payments;

public static class PaymentWebhookEventTypes
{
    public const string DepositSucceeded = "deposit.succeeded";
    public const string DepositFailed = "deposit.failed";

    public static bool TryGetOrderType(string eventType, out PaymentOrderType orderType)
    {
        switch (eventType)
        {
            case DepositSucceeded:
            case DepositFailed:
                orderType = PaymentOrderType.Deposit;
                return true;
            default:
                orderType = default;
                return false;
        }
    }
}
