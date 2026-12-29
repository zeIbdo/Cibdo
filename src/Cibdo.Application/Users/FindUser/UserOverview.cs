using Cibdo.Application.Wallets;

namespace Cibdo.Application.Users.FindUser;

public sealed record UserOverview(
    Guid Id,
    string Username,
    string Email,
    string? Phone,
    string Role,
    string Status,
    string Tier,
    DateTimeOffset? LockedUntil,
    DateTimeOffset CreatedAt,
    WalletResponse? Wallet);
