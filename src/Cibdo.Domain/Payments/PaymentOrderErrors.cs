using Cibdo.Domain.Common;

namespace Cibdo.Domain.Payments;

public static class PaymentOrderErrors
{
    public static readonly Error InvalidUser = Error.Validation("PaymentOrder.InvalidUser", "A payment order must belong to a valid user.");

    public static readonly Error InvalidAmount = Error.Validation("PaymentOrder.InvalidAmount", "Amount must be greater than zero.");

    public static readonly Error InvalidIdempotencyKey = Error.Validation("PaymentOrder.InvalidIdempotencyKey", "Idempotency key must be 1-100 characters.");

    public static readonly Error InvalidProviderReference = Error.Validation("PaymentOrder.InvalidProviderReference", "Provider reference must be 1-100 characters.");

    public static readonly Error ProviderReferenceAlreadySet = Error.Conflict("PaymentOrder.ProviderReferenceAlreadySet", "This payment order already has a different provider reference.");

    public static readonly Error InvalidLedgerTransaction = Error.Validation("PaymentOrder.InvalidLedgerTransaction", "A succeeded payment order must point to its ledger transaction.");

    public static readonly Error InvalidFailureCode = Error.Validation("PaymentOrder.InvalidFailureCode", "Failure code must be 1-100 characters.");

    public static readonly Error NotPending = Error.Conflict("PaymentOrder.NotPending", "This payment order is already finished.");
}
