namespace Cibdo.Domain.Accounts;

public interface IAccountRepository
{
    Task<bool> ExistsAsync(Guid walletId, string currency, CancellationToken cancellationToken = default);

    void Add(Account account);
}
