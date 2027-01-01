using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Audit;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Transfers.ReverseTransfer;

public sealed class ReverseTransferCommandHandler : ICommandHandler<ReverseTransferCommand, Result<ReverseTransferResponse>>
{
    private readonly ILedgerTransactionRepository _ledgerTransactionRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IAuditEntryRepository _auditEntryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ReverseTransferCommandHandler(
        ILedgerTransactionRepository ledgerTransactionRepository,
        IAccountRepository accountRepository,
        IWalletRepository walletRepository,
        IAuditEntryRepository auditEntryRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _ledgerTransactionRepository = ledgerTransactionRepository;
        _accountRepository = accountRepository;
        _walletRepository = walletRepository;
        _auditEntryRepository = auditEntryRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result<ReverseTransferResponse>> Handle(ReverseTransferCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var transfer = await _ledgerTransactionRepository.GetByIdAsync(command.TransferId, cancellationToken);
        if (transfer is null || transfer.Type != TransactionType.Transfer)
        {
            return TransferErrors.NotFound;
        }

        var senderAccountId = transfer.Entries.Single(e => e.Direction == EntryDirection.Debit).AccountId;
        var recipientAccountId = transfer.Entries.Single(e => e.Direction == EntryDirection.Credit).AccountId;
        var accountIds = new List<Guid> { senderAccountId, recipientAccountId };

        Guid? fraudLossAccountId = null;
        if (command.CoverShortfall)
        {
            fraudLossAccountId = await _accountRepository.GetFraudLossAccountIdAsync(transfer.Currency, cancellationToken)
                ?? throw new InvalidOperationException($"There is no fraud-loss account for {transfer.Currency}.");
            accountIds.Add(fraudLossAccountId.Value);
        }

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var lockedAccounts = await _accountRepository.LockAsync(accountIds, cancellationToken);
        var senderAccount = lockedAccounts.Single(a => a.Id == senderAccountId);
        var recipientAccount = lockedAccounts.Single(a => a.Id == recipientAccountId);
        var fraudLossAccount = lockedAccounts.SingleOrDefault(a => a.Id == fraudLossAccountId);

        var adminWallet = await _walletRepository.GetByUserIdAsync(command.AdminId, cancellationToken);
        if (adminWallet is { })
        {
            if (senderAccount.WalletId == adminWallet.Id)
            {
                return AuditErrors.OwnAccount;
            }
        }

        var reversalResult = transfer.ReverseTransfer(senderAccount, recipientAccount, fraudLossAccount, _timeProvider.GetUtcNow());
        if (reversalResult.IsFailure)
        {
            return reversalResult.Error;
        }

        var reversal = reversalResult.Value;
        _ledgerTransactionRepository.Add(reversal);

        var auditResult = await CreateAuditEntryAsync(command, recipientAccount, cancellationToken);
        if (auditResult.IsFailure)
        {
            return auditResult.Error;
        }

        _auditEntryRepository.Add(auditResult.Value);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return LedgerErrors.AlreadyReversed;
        }

        await transaction.CommitAsync(cancellationToken);

        return new ReverseTransferResponse(
            reversal.Id,
            reversal.Currency,
            reversal.Amount,
            DebitOf(reversal, recipientAccountId),
            DebitOf(reversal, fraudLossAccountId));
    }

    private async Task<Result<AuditEntry>> CreateAuditEntryAsync(
        ReverseTransferCommand command,
        Account recipientAccount,
        CancellationToken cancellationToken)
    {
        var recipientWallet = recipientAccount.WalletId is { } walletId
            ? await _walletRepository.GetByIdAsync(walletId, cancellationToken)
            : null;
        if (recipientWallet is null)
        {
            return WalletErrors.NotFound;
        }

        return AuditEntry.Create(
            command.AdminId,
            AuditAction.TransferReversed,
            recipientWallet.UserId,
            command.Reason,
            command.TransferId);
    }

    private static long DebitOf(LedgerTransaction reversal, Guid? accountId) =>
        reversal.Entries
            .Where(e => e.AccountId == accountId && e.Direction == EntryDirection.Debit)
            .Sum(e => e.Amount);
}
