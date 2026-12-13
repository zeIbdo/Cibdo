using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Transfers.CreateTransfer;

public sealed record CreateTransferCommand(
    Guid UserId,
    string IdempotencyKey,
    string Recipient,
    string Currency,
    long Amount,
    string? Note) : ICommand<Result<CreateTransferResult>>;
