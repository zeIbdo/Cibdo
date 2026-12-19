using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Payments.CreateDeposit;

public sealed record CreateDepositCommand(
    Guid UserId,
    string IdempotencyKey,
    string Currency,
    long Amount) : ICommand<Result<CreatePaymentResult>>;
