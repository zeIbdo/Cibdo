using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Payments.GetPayment;

public sealed class GetPaymentQueryHandler : IQueryHandler<GetPaymentQuery, Result<PaymentOrderResponse>>
{
    private readonly IPaymentQueries _paymentQueries;

    public GetPaymentQueryHandler(IPaymentQueries paymentQueries)
    {
        _paymentQueries = paymentQueries;
    }

    public async ValueTask<Result<PaymentOrderResponse>> Handle(GetPaymentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var payment = await _paymentQueries.GetForUserAsync(query.PaymentOrderId, query.UserId, cancellationToken);
        if (payment is null)
        {
            return PaymentErrors.NotFound;
        }

        return payment;
    }
}
