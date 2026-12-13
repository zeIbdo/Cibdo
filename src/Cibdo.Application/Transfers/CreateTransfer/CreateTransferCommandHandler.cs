using Cibdo.Application.Abstractions.Data;
using Cibdo.Application.Abstractions.Idempotency;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Transfers.CreateTransfer;

public sealed class CreateTransferCommandHandler : ICommandHandler<CreateTransferCommand, Result<CreateTransferResult>>
{
    private static readonly TimeSpan DailyLimitWindow = TimeSpan.FromHours(24);

    private readonly IUserRepository _userRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly ITierRepository _tierRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ILedgerTransactionRepository _ledgerTransactionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CreateTransferCommandHandler(
        IUserRepository userRepository,
        IWalletRepository walletRepository,
        ICurrencyRepository currencyRepository,
        ITierRepository tierRepository,
        IAccountRepository accountRepository,
        ILedgerTransactionRepository ledgerTransactionRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _walletRepository = walletRepository;
        _currencyRepository = currencyRepository;
        _tierRepository = tierRepository;
        _accountRepository = accountRepository;
        _ledgerTransactionRepository = ledgerTransactionRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<CreateTransferResult>> Handle(CreateTransferCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = _timeProvider.GetUtcNow();

        if (!CurrencyCodeRules.TryNormalize(command.Currency, out var currencyCode))
        {
            return CurrencyErrors.NotSupported;
        }

        var senderWallet = await _walletRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (senderWallet is null)
        {
            return WalletErrors.NotFound;
        }

        var recipient = await _userRepository.GetByUsernameOrEmailAsync(
            command.Recipient.Trim().ToLowerInvariant(),
            cancellationToken);
        if (recipient is null)
        {
            return TransferErrors.RecipientNotFound;
        }

        if (recipient.Id == command.UserId)
        {
            return TransferErrors.SelfTransfer;
        }

        var recipientWallet = await _walletRepository.GetByUserIdAsync(recipient.Id, cancellationToken);
        if (recipientWallet is null)
        {
            return TransferErrors.RecipientNotFound;
        }

        var earlierTransfer = await _ledgerTransactionRepository.GetByIdempotencyKeyAsync(
            command.UserId,
            command.IdempotencyKey,
            cancellationToken);
        if (earlierTransfer is not null)
        {
            var earlierRecipientAccountId = await _accountRepository.GetIdAsync(recipientWallet.Id, currencyCode, cancellationToken);
            return Replay(earlierTransfer, earlierRecipientAccountId, recipient.Username, currencyCode, command);
        }

        if (!senderWallet.CanTransact)
        {
            return WalletErrors.NotActive;
        }

        if (!recipientWallet.CanTransact)
        {
            return TransferErrors.RecipientCannotReceive;
        }

        var currency = await _currencyRepository.GetByCodeAsync(currencyCode, cancellationToken);
        if (currency is null || !currency.IsActive)
        {
            return CurrencyErrors.NotSupported;
        }

        var sender = await _userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (sender is null)
        {
            return UserErrors.NotFound;
        }

        var tier = await _tierRepository.GetByIdAsync(sender.TierId, cancellationToken);
        var limit = tier?.Limits.FirstOrDefault(l => l.Currency == currencyCode);
        if (limit is null)
        {
            return CurrencyErrors.NotSupported;
        }

        if (command.Amount > limit.MaxPerTransfer)
        {
            return TransferErrors.AboveMaxPerTransfer;
        }

        var senderAccountId = await _accountRepository.GetIdAsync(senderWallet.Id, currencyCode, cancellationToken);
        if (senderAccountId is null)
        {
            return TransferErrors.NoSourceAccount;
        }

        var amountResult = Money.Create(command.Amount, currencyCode);
        if (amountResult.IsFailure)
        {
            return amountResult.Error;
        }

        var newRecipientAccountResult = Account.CreateForWallet(recipientWallet.Id, currencyCode);
        if (newRecipientAccountResult.IsFailure)
        {
            return newRecipientAccountResult.Error;
        }

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _accountRepository.AddIfMissingAsync(newRecipientAccountResult.Value, now, cancellationToken);
        var recipientAccountId = await _accountRepository.GetIdAsync(recipientWallet.Id, currencyCode, cancellationToken)
            ?? throw new InvalidOperationException("The recipient's account should exist at this point.");

        var lockedAccounts = await _accountRepository.LockAsync([senderAccountId.Value, recipientAccountId], cancellationToken);

        earlierTransfer = await _ledgerTransactionRepository.GetByIdempotencyKeyAsync(
            command.UserId,
            command.IdempotencyKey,
            cancellationToken);
        if (earlierTransfer is not null)
        {
            return Replay(earlierTransfer, recipientAccountId, recipient.Username, currencyCode, command);
        }

        var sentInWindow = await _ledgerTransactionRepository.SumTransfersSinceAsync(
            command.UserId,
            currencyCode,
            now - DailyLimitWindow,
            cancellationToken);
        if (sentInWindow + command.Amount > limit.DailyMax)
        {
            return TransferErrors.DailyLimitExceeded;
        }

        var from = lockedAccounts.Single(a => a.Id == senderAccountId.Value);
        var to = lockedAccounts.Single(a => a.Id == recipientAccountId);

        var transferResult = LedgerTransaction.CreateTransfer(
            from,
            to,
            amountResult.Value,
            command.IdempotencyKey,
            command.UserId,
            now,
            command.Note);
        if (transferResult.IsFailure)
        {
            return transferResult.Error;
        }

        var transfer = transferResult.Value;
        _ledgerTransactionRepository.Add(transfer);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return IdempotencyErrors.KeyReused;
        }

        await transaction.CommitAsync(cancellationToken);

        return new CreateTransferResult(ToResponse(transfer, recipient.Username), Replayed: false);
    }

    private static Result<CreateTransferResult> Replay(
        LedgerTransaction earlierTransfer,
        Guid? recipientAccountId,
        string recipientUsername,
        string currency,
        CreateTransferCommand command)
    {
        var isSameRequest =
            earlierTransfer.Type == TransactionType.Transfer &&
            earlierTransfer.Currency == currency &&
            earlierTransfer.Amount == command.Amount &&
            earlierTransfer.Note == LedgerTransaction.NormalizeNote(command.Note) &&
            earlierTransfer.Entries.Any(e => e.Direction == EntryDirection.Credit && e.AccountId == recipientAccountId);

        if (!isSameRequest)
        {
            return IdempotencyErrors.KeyReused;
        }

        return new CreateTransferResult(ToResponse(earlierTransfer, recipientUsername), Replayed: true);
    }

    private static TransferResponse ToResponse(LedgerTransaction transfer, string recipientUsername) => new(
        transfer.Id,
        recipientUsername,
        transfer.Currency,
        transfer.Amount,
        transfer.Note,
        transfer.Status.ToString(),
        transfer.CreatedAt);
}
