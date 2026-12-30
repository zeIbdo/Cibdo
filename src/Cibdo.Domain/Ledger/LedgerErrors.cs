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

    public static readonly Error InvalidProviderReference = Error.Validation("Ledger.InvalidProviderReference", "Provider reference must be 1-100 characters.");

    public static readonly Error InvalidDepositAccounts = Error.Validation("Ledger.InvalidDepositAccounts", "A deposit moves money from a system cash account into a wallet account.");

    public static readonly Error InvalidWithdrawalAccounts = Error.Validation("Ledger.InvalidWithdrawalAccounts", "A withdrawal moves money from a wallet account into a system cash account.");

    public static readonly Error InvalidReversalAccounts = Error.Validation("Ledger.InvalidReversalAccounts", "A reversal must use the same accounts as the original transaction.");

    public static readonly Error NotReversible = Error.Conflict("Ledger.NotReversible", "Only a completed transfer can be reversed.");

    public static readonly Error AlreadyReversed = Error.Conflict("Ledger.AlreadyReversed", "This transfer has already been reversed.");

    public static readonly Error RecipientBalanceTooLow = Error.Conflict("Ledger.RecipientBalanceTooLow", "The recipient no longer has enough money. Reverse with the shortfall covered to refund the sender anyway.");

    public static readonly Error NotPending = Error.Conflict("Ledger.NotPending", "This transaction is already finished.");
}
