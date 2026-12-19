using Cibdo.Application.Abstractions.Data;
using Cibdo.Application.Abstractions.Idempotency;
using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Common;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Payments;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Payments.CreateDeposit;

public sealed class CreateDepositCommandHandler : ICommandHandler<CreateDepositCommand, Result<CreatePaymentResult>>
{
    private readonly IPaymentOrderRepository _paymentOrderRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IPaymentProvider _paymentProvider;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDepositCommandHandler(
        IPaymentOrderRepository paymentOrderRepository,
        IWalletRepository walletRepository,
        ICurrencyRepository currencyRepository,
        IPaymentProvider paymentProvider,
        IUnitOfWork unitOfWork)
    {
        _paymentOrderRepository = paymentOrderRepository;
        _walletRepository = walletRepository;
        _currencyRepository = currencyRepository;
        _paymentProvider = paymentProvider;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result<CreatePaymentResult>> Handle(CreateDepositCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!CurrencyCodeRules.TryNormalize(command.Currency, out var currencyCode))
        {
            return CurrencyErrors.NotSupported;
        }

        var earlierOrder = await _paymentOrderRepository.GetByIdempotencyKeyAsync(command.UserId, command.IdempotencyKey, cancellationToken);
        if (earlierOrder is not null)
        {
            return Replay(earlierOrder, currencyCode, command.Amount);
        }

        var wallet = await _walletRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (wallet is null)
        {
            return WalletErrors.NotFound;
        }

        if (!wallet.CanTransact)
        {
            return WalletErrors.NotActive;
        }

        var currency = await _currencyRepository.GetByCodeAsync(currencyCode, cancellationToken);
        if (currency is null || !currency.IsActive)
        {
            return CurrencyErrors.NotSupported;
        }

        var amountResult = Money.Create(command.Amount, currencyCode);
        if (amountResult.IsFailure)
        {
            return amountResult.Error;
        }

        var orderResult = PaymentOrder.CreateDeposit(command.UserId, amountResult.Value, command.IdempotencyKey);
        if (orderResult.IsFailure)
        {
            return orderResult.Error;
        }

        var order = orderResult.Value;
        _paymentOrderRepository.Add(order);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            var winner = await _paymentOrderRepository.GetByIdempotencyKeyAsync(command.UserId, command.IdempotencyKey, cancellationToken);
            return winner is null ? IdempotencyErrors.KeyReused : Replay(winner, currencyCode, command.Amount);
        }

        var providerResult = await RequestFromProviderAsync(order, amountResult.Value, cancellationToken);
        if (providerResult.IsFailure)
        {
            return providerResult.Error;
        }

        return new CreatePaymentResult(PaymentOrderResponse.From(order), Replayed: false);
    }

    private async Task<Result> RequestFromProviderAsync(PaymentOrder order, Money amount, CancellationToken cancellationToken)
    {
        var providerReference = await _paymentProvider.RequestDepositAsync(order.Id, amount, cancellationToken);
        var result = order.AttachProviderReference(providerReference);
        if (result.IsFailure)
        {
            return result.Error;
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Result<CreatePaymentResult> Replay(PaymentOrder earlierOrder, string currency, long amount)
    {
        if (earlierOrder.Currency != currency || earlierOrder.Amount != amount || earlierOrder.Type != PaymentOrderType.Deposit)
        {
            return IdempotencyErrors.KeyReused;
        }

        return new CreatePaymentResult(PaymentOrderResponse.From(earlierOrder), Replayed: true);
    }
}
