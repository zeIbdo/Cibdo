namespace Cibdo.Application.Wallets;

public interface IWalletQueries
{
    Task<WalletResponse?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
