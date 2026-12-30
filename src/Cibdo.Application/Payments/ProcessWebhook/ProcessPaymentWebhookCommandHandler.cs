using Cibdo.Application.Abstractions.Data;
using Cibdo.Application.Abstractions.Payments;
using Cibdo.Application.Abstractions.Webhooks;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Payments;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Payments.ProcessWebhook;

public sealed class ProcessPaymentWebhookCommandHandler : ICommandHandler<ProcessPaymentWebhookCommand, Result>
{
    public const string DefaultFailureCode = "provider_declined";

    private readonly IWebhookInbox _webhookInbox;
    private readonly IPaymentOrderRepository _paymentOrderRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ILedgerTransactionRepository _ledgerTransactionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ProcessPaymentWebhookCommandHandler(
        IWebhookInbox webhookInbox,
        IPaymentOrderRepository paymentOrderRepository,
        IWalletRepository walletRepository,
        IAccountRepository accountRepository,
        ILedgerTransactionRepository ledgerTransactionRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _webhookInbox = webhookInbox;
        _paymentOrderRepository = paymentOrderRepository;
        _walletRepository = walletRepository;
        _accountRepository = accountRepository;
        _ledgerTransactionRepository = ledgerTransactionRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result> Handle(ProcessPaymentWebhookCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!PaymentWebhookEventTypes.TryGetOrderType(command.EventType, out var orderType))
        {
            return Result.Success();
        }

        var now = _timeProvider.GetUtcNow();

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        if (!await _webhookInbox.TryRecordAsync(command.WebhookId, now, cancellationToken))
        {
            return Result.Success();
        }

        var order = await _paymentOrderRepository.GetByIdForUpdateAsync(command.PaymentOrderId, cancellationToken);
        if (order is null)
        {
            return PaymentErrors.NotFound;
        }

        if (order.Type != orderType)
        {
            return PaymentErrors.EventDoesNotMatchOrder;
        }

        if (command.ProviderReference is not null && order.AttachProviderReference(command.ProviderReference).IsFailure)
        {
            return PaymentErrors.EventDoesNotMatchOrder;
        }

        var outcome = await ApplyEventAsync(order, command, now, cancellationToken);
        if (outcome.IsFailure)
        {
            return outcome;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<Result> ApplyEventAsync(PaymentOrder order, ProcessPaymentWebhookCommand command, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (order.IsFinished)
        {
            return Result.Success();
        }

        var failureCode = command.FailureCode ?? DefaultFailureCode;

        return command.EventType switch
        {
            PaymentWebhookEventTypes.DepositSucceeded => await SettleDepositAsync(order, now, cancellationToken),
            PaymentWebhookEventTypes.DepositFailed => order.MarkFailed(failureCode, now),
            PaymentWebhookEventTypes.WithdrawalSucceeded => await CompleteWithdrawalAsync(order, now, cancellationToken),
            PaymentWebhookEventTypes.WithdrawalFailed => await ReverseWithdrawalAsync(order, failureCode, now, cancellationToken),
            _ => throw new InvalidOperationException($"Unhandled payment event type {command.EventType}.")
        };
    }

    private async Task<Result> CompleteWithdrawalAsync(PaymentOrder order, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hold = await GetHoldAsync(order, cancellationToken);
        var result = hold.Complete(now);
        if (result.IsFailure)
        {
            return result.Error;
        }
        return order.MarkSucceeded(hold.Id, now);
    }

    private async Task<Result> ReverseWithdrawalAsync(PaymentOrder order, string failureCode, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hold = await GetHoldAsync(order, cancellationToken);
        var lockedAccounts = await _accountRepository.LockAsync(hold.Entries.Select(e => e.AccountId).ToList(), cancellationToken);
        var cashAccount = lockedAccounts.Single(a => a.IsSystem);
        var walletAccount = lockedAccounts.Single(a => a.IsSystem == false);
        var result = hold.ReverseWithdrawal(walletAccount, cashAccount, now);
        if (result.IsFailure)
        {
            return result.Error;
        }
        _ledgerTransactionRepository.Add(result.Value);
        return order.MarkFailed(failureCode, now);
    }

    private async Task<LedgerTransaction> GetHoldAsync(PaymentOrder order, CancellationToken cancellationToken)
    {
        var hold = order.LedgerTransactionId is { } holdId
            ? await _ledgerTransactionRepository.GetByIdAsync(holdId, cancellationToken)
            : null;

        return hold ?? throw new InvalidOperationException($"Withdrawal {order.Id} has no ledger transaction.");
    }

    private async Task<Result> SettleDepositAsync(PaymentOrder order, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var wallet = await _walletRepository.GetByUserIdAsync(order.UserId, cancellationToken);
        if (wallet is null)
        {
            return WalletErrors.NotFound;
        }

        var newAccountResult = Account.CreateForWallet(wallet.Id, order.Currency);
        if (newAccountResult.IsFailure)
        {
            return newAccountResult.Error;
        }

        await _accountRepository.AddIfMissingAsync(newAccountResult.Value, now, cancellationToken);
        var walletAccountId = await _accountRepository.GetIdAsync(wallet.Id, order.Currency, cancellationToken)
            ?? throw new InvalidOperationException("The wallet account should exist at this point.");
        var cashAccountId = await _accountRepository.GetCashAccountIdAsync(order.Currency, cancellationToken)
            ?? throw new InvalidOperationException($"There is no cash account for {order.Currency}.");

        var lockedAccounts = await _accountRepository.LockAsync([walletAccountId, cashAccountId], cancellationToken);
        var walletAccount = lockedAccounts.Single(a => a.Id == walletAccountId);
        var cashAccount = lockedAccounts.Single(a => a.Id == cashAccountId);

        var amountResult = Money.Create(order.Amount, order.Currency);
        if (amountResult.IsFailure)
        {
            return amountResult.Error;
        }

        var depositResult = LedgerTransaction.CreateDeposit(
            cashAccount,
            walletAccount,
            amountResult.Value,
            order.ProviderReference ?? order.Id.ToString(),
            order.Id.ToString(),
            now);
        if (depositResult.IsFailure)
        {
            return depositResult.Error;
        }

        _ledgerTransactionRepository.Add(depositResult.Value);
        return order.MarkSucceeded(depositResult.Value.Id, now);
    }
}
