using Cibdo.Application.Abstractions.Data;
using Cibdo.Application.Abstractions.Idempotency;
using Cibdo.Application.Abstractions.Payments;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Payments;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Payments.CreateWithdrawal;

public sealed class CreateWithdrawalCommandHandler : ICommandHandler<CreateWithdrawalCommand, Result<CreatePaymentResult>>
{
    private readonly IPaymentOrderRepository _paymentOrderRepository;
    private readonly IUserRepository _userRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly ITierRepository _tierRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ILedgerTransactionRepository _ledgerTransactionRepository;
    private readonly IPaymentProvider _paymentProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CreateWithdrawalCommandHandler(
        IPaymentOrderRepository paymentOrderRepository,
        IUserRepository userRepository,
        IWalletRepository walletRepository,
        ICurrencyRepository currencyRepository,
        ITierRepository tierRepository,
        IAccountRepository accountRepository,
        ILedgerTransactionRepository ledgerTransactionRepository,
        IPaymentProvider paymentProvider,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _paymentOrderRepository = paymentOrderRepository;
        _userRepository = userRepository;
        _walletRepository = walletRepository;
        _currencyRepository = currencyRepository;
        _tierRepository = tierRepository;
        _accountRepository = accountRepository;
        _ledgerTransactionRepository = ledgerTransactionRepository;
        _paymentProvider = paymentProvider;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<CreatePaymentResult>> Handle(CreateWithdrawalCommand command, CancellationToken cancellationToken)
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

        var user = await _userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var tier = await _tierRepository.GetByIdAsync(user.TierId, cancellationToken);
        var limit = tier?.Limits.FirstOrDefault(l => l.Currency == currencyCode);
        if (limit is null)
        {
            return CurrencyErrors.NotSupported;
        }

        if (command.Amount > limit.MaxPerTransfer)
        {
            return WithdrawalErrors.AboveMaxPerWithdrawal;
        }

        var walletAccountId = await _accountRepository.GetIdAsync(wallet.Id, currencyCode, cancellationToken);
        if (walletAccountId is null)
        {
            return WithdrawalErrors.NoSourceAccount;
        }

        var cashAccountId = await _accountRepository.GetCashAccountIdAsync(currencyCode, cancellationToken)
            ?? throw new InvalidOperationException($"There is no cash account for {currencyCode}.");

        var amountResult = Money.Create(command.Amount, currencyCode);
        if (amountResult.IsFailure)
        {
            return amountResult.Error;
        }

        var holdResult = await PlaceHoldAsync(
            command,
            amountResult.Value,
            walletAccountId.Value,
            cashAccountId,
            limit.DailyMax,
            cancellationToken);
        if (holdResult.IsFailure)
        {
            return holdResult.Error;
        }

        var order = holdResult.Value.Order;
        if (holdResult.Value.AlreadyExisted)
        {
            return Replay(order, currencyCode, command.Amount);
        }

        var providerReference = await _paymentProvider.RequestPayoutAsync(order.Id, amountResult.Value, cancellationToken);
        var attachResult = order.AttachProviderReference(providerReference);
        if (attachResult.IsFailure)
        {
            return attachResult.Error;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreatePaymentResult(PaymentOrderResponse.From(order), Replayed: false);
    }

    private async Task<Result<Hold>> PlaceHoldAsync(
        CreateWithdrawalCommand command,
        Money amount,
        Guid walletAccountId,
        Guid cashAccountId,
        long dailyMax,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var lockedAccounts = await _accountRepository.LockAsync([walletAccountId, cashAccountId], cancellationToken);

        var earlierOrder = await _paymentOrderRepository.GetByIdempotencyKeyAsync(command.UserId, command.IdempotencyKey, cancellationToken);
        if (earlierOrder is not null)
        {
            return new Hold(earlierOrder, AlreadyExisted: true);
        }

        var outgoingInWindow = await _ledgerTransactionRepository.SumOutgoingSinceAsync(
            command.UserId,
            amount.Currency,
            _timeProvider.GetUtcNow() - TierLimit.DailyWindow,
            cancellationToken);
        if (outgoingInWindow + amount.Amount > dailyMax)
        {
            return WithdrawalErrors.DailyLimitExceeded;
        }

        var walletAccount = lockedAccounts.Single(a => a.Id == walletAccountId);
        var cashAccount = lockedAccounts.Single(a => a.Id == cashAccountId);

        var withdrawalResult = LedgerTransaction.CreateWithdrawal(
            walletAccount,
            cashAccount,
            amount,
            command.IdempotencyKey,
            command.UserId);
        if (withdrawalResult.IsFailure)
        {
            return withdrawalResult.Error;
        }

        var orderResult = PaymentOrder.CreateWithdrawal(
            command.UserId,
            amount,
            command.IdempotencyKey,
            withdrawalResult.Value.Id);
        if (orderResult.IsFailure)
        {
            return orderResult.Error;
        }

        _ledgerTransactionRepository.Add(withdrawalResult.Value);
        _paymentOrderRepository.Add(orderResult.Value);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return IdempotencyErrors.KeyReused;
        }

        await transaction.CommitAsync(cancellationToken);

        return new Hold(orderResult.Value, AlreadyExisted: false);
    }

    private static Result<CreatePaymentResult> Replay(PaymentOrder earlierOrder, string currency, long amount)
    {
        if (earlierOrder.Type != PaymentOrderType.Withdrawal || earlierOrder.Currency != currency || earlierOrder.Amount != amount)
        {
            return IdempotencyErrors.KeyReused;
        }

        return new CreatePaymentResult(PaymentOrderResponse.From(earlierOrder), Replayed: true);
    }

    private sealed record Hold(PaymentOrder Order, bool AlreadyExisted);
}
