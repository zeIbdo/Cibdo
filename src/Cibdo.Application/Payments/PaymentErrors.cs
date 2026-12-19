using Cibdo.Domain.Common;

namespace Cibdo.Application.Payments;

public static class PaymentErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Payment.NotFound",
        "The payment was not found.");
}
