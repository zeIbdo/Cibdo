using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Payments.GetPayment;

public sealed record GetPaymentQuery(Guid UserId, Guid PaymentOrderId) : IQuery<Result<PaymentOrderResponse>>;
