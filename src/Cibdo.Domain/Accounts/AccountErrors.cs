using Cibdo.Domain.Common;

namespace Cibdo.Domain.Accounts;

public static class AccountErrors
{
    public static readonly Error InvalidWallet = Error.Validation("Account.InvalidWallet", "Account must belong to a valid wallet.");

    public static readonly Error InvalidCode = Error.Validation("Account.InvalidCode", "System account code must be 1-50 characters.");

    public static readonly Error InvalidCurrency = Error.Validation("Account.InvalidCurrency", "Currency code must be 3 letters.");

    public static readonly Error InvalidAmount = Error.Validation("Account.InvalidAmount", "Amount must be greater than zero.");

    public static readonly Error CurrencyMismatch = Error.Validation(
        "Account.CurrencyMismatch",
        "The amount's currency doesn't match the account's currency.");

    public static readonly Error InsufficientBalance = Error.Conflict("Account.InsufficientBalance", "The account balance is too low for this operation.");

    public static readonly Error AlreadyExists = Error.Conflict("Account.AlreadyExists", "You already have an account in this currency.");
}
