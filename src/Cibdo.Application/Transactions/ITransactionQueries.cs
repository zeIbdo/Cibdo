namespace Cibdo.Application.Transactions;

public interface ITransactionQueries
{
    Task<IReadOnlyList<TransactionHistoryRow>> GetHistoryAsync(TransactionHistoryFilter filter, CancellationToken cancellationToken = default);

    Task<TransferDetails?> GetTransferAsync(Guid transferId, CancellationToken cancellationToken = default);
}
