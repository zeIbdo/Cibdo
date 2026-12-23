using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Payments.CreateWithdrawal;

public sealed record CreateWithdrawalCommand(
    Guid UserId,
    string IdempotencyKey,
    string Currency,
    long Amount) : ICommand<Result<CreatePaymentResult>>;
