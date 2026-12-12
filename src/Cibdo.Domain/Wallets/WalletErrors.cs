using Cibdo.Domain.Common;

namespace Cibdo.Domain.Wallets;

public static class WalletErrors
{
    public static readonly Error InvalidUser = Error.Validation("Wallet.InvalidUser", "Wallet must belong to a valid user.");

    public static readonly Error AlreadyFrozen = Error.Conflict("Wallet.AlreadyFrozen", "This wallet is already frozen.");

    public static readonly Error NotFrozen = Error.Conflict("Wallet.NotFrozen", "This wallet is not frozen.");

    public static readonly Error AlreadyClosed = Error.Conflict("Wallet.AlreadyClosed", "This wallet is already closed.");

    public static readonly Error Closed = Error.Conflict("Wallet.Closed", "This wallet is closed and can't be changed.");

    public static readonly Error NotFound = Error.NotFound("Wallet.NotFound", "The wallet was not found.");

    public static readonly Error NotActive = Error.Conflict("Wallet.NotActive", "This wallet is frozen or closed.");
}
