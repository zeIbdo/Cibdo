using Cibdo.Domain.Common;

namespace Cibdo.Domain.Ledger;

public static class LedgerErrors
{
    public static readonly Error InvalidAmount = Error.Validation("Ledger.InvalidAmount", "Amount must be greater than zero.");

    public static readonly Error InvalidIdempotencyKey = Error.Validation("Ledger.InvalidIdempotencyKey", "Idempotency key must be 1-100 characters.");

    public static readonly Error InvalidInitiator = Error.Validation("Ledger.InvalidInitiator", "Transaction must have a valid initiating user.");

    public static readonly Error SameAccount = Error.Validation("Ledger.SameAccount", "Can't transfer money to the same account.");

    public static readonly Error SystemAccountNotAllowed = Error.Validation("Ledger.SystemAccountNotAllowed", "Transfers are only allowed between wallet accounts.");

    public static readonly Error CurrencyMismatch = Error.Validation("Ledger.CurrencyMismatch", "Both accounts and the amount must use the same currency.");

    public static readonly Error InvalidNote = Error.Validation("Ledger.InvalidNote", "A note can be at most 140 characters.");
}
