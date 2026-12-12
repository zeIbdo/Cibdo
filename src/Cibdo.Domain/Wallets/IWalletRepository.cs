namespace Cibdo.Domain.Wallets;

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(Wallet wallet);
}
