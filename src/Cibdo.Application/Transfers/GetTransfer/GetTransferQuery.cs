using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Transfers.GetTransfer;

public sealed record GetTransferQuery(Guid UserId, Guid TransferId) : IQuery<Result<TransferDetailsResponse>>;
