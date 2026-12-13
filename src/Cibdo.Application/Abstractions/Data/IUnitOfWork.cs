namespace Cibdo.Application.Abstractions.Data;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDatabaseTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
