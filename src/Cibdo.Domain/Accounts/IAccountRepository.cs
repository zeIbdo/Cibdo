namespace Cibdo.Domain.Accounts;

public interface IAccountRepository
{
    Task<bool> ExistsAsync(Guid walletId, string currency, CancellationToken cancellationToken = default);

    Task<Guid?> GetIdAsync(Guid walletId, string currency, CancellationToken cancellationToken = default);

    Task<Guid?> GetCashAccountIdAsync(string currency, CancellationToken cancellationToken = default);

    Task<Guid?> GetFraudLossAccountIdAsync(string currency, CancellationToken cancellationToken = default);

    Task AddIfMissingAsync(Account account, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Account>> LockAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken = default);

    void Add(Account account);
}
