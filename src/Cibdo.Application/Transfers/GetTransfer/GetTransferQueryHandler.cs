using Cibdo.Application.Transactions;
using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Transfers.GetTransfer;

public sealed class GetTransferQueryHandler : IQueryHandler<GetTransferQuery, Result<TransferDetailsResponse>>
{
    private readonly ITransactionQueries _transactionQueries;

    public GetTransferQueryHandler(ITransactionQueries transactionQueries)
    {
        _transactionQueries = transactionQueries;
    }

    public async ValueTask<Result<TransferDetailsResponse>> Handle(GetTransferQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var transfer = await _transactionQueries.GetTransferAsync(query.TransferId, cancellationToken);
        if (transfer is null || (transfer.SenderUserId != query.UserId && transfer.RecipientUserId != query.UserId))
        {
            return TransferErrors.NotFound;
        }

        return new TransferDetailsResponse(
            transfer.Id,
            transfer.Sender,
            transfer.Recipient,
            transfer.Currency,
            transfer.Amount,
            transfer.Note,
            transfer.Status,
            transfer.CreatedAt);
    }
}
