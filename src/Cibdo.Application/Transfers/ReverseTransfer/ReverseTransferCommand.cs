using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Transfers.ReverseTransfer;

public sealed record ReverseTransferCommand(
    Guid AdminId,
    Guid TransferId,
    bool CoverShortfall,
    string Reason) : ICommand<Result<ReverseTransferResponse>>;
