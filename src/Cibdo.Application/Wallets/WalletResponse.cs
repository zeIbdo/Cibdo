namespace Cibdo.Application.Wallets;

public sealed record WalletResponse(Guid Id, string Status, IReadOnlyList<AccountResponse> Accounts);
