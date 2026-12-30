namespace Cibdo.Domain.Wallets;

public interface IWalletRepository
{
    Task<Wallet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Wallet?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(Wallet wallet);
}
