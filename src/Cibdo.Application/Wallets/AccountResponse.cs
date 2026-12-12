namespace Cibdo.Application.Wallets;

public sealed record AccountResponse(Guid Id, string Currency, long Balance);
