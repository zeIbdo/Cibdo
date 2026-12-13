using Cibdo.Domain.Common;

namespace Cibdo.Application.Transfers;

public static class TransferErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Transfer.NotFound",
        "The transfer was not found.");

    public static readonly Error RecipientNotFound = Error.NotFound(
        "Transfer.RecipientNotFound",
        "No user with this username or email was found.");

    public static readonly Error SelfTransfer = Error.Validation(
        "Transfer.SelfTransfer",
        "You can't send money to yourself.");

    public static readonly Error RecipientCannotReceive = Error.Conflict(
        "Transfer.RecipientCannotReceive",
        "The recipient's wallet can't receive money right now.");

    public static readonly Error NoSourceAccount = Error.Conflict(
        "Transfer.NoSourceAccount",
        "You don't have an account in this currency.");

    public static readonly Error AboveMaxPerTransfer = Error.Conflict(
        "Transfer.AboveMaxPerTransfer",
        "The amount is above your limit for a single transfer.");

    public static readonly Error DailyLimitExceeded = Error.Conflict(
        "Transfer.DailyLimitExceeded",
        "This transfer would go over your limit for the last 24 hours.");
}
