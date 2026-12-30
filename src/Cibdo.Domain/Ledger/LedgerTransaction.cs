using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;

namespace Cibdo.Domain.Ledger;

public sealed class LedgerTransaction : Entity<Guid>, IHasCreatedAt
{
    public const int MaxIdempotencyKeyLength = 100;
    public const int MaxNoteLength = 140;
    public const int MaxProviderReferenceLength = 100;
    private readonly List<Entry> _entries = [];
    public IReadOnlyCollection<Entry> Entries => _entries.AsReadOnly();
    public DateTimeOffset CreatedAt { get; private set; }
    public TransactionStatus Status { get; private set; }
    public TransactionType Type { get; private set; }
    public string Currency { get; private set; }
    public long Amount { get; private set; }
    public string IdempotencyKey { get; private set; }
    public Guid? InitiatedBy { get; private set; }
    public string? ProviderReference { get; private set; }
    public Guid? ReversesTransactionId { get; private set; }
    public string? FailureCode { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private LedgerTransaction()
    {
        Currency = null!;
        IdempotencyKey = null!;
    }

    private LedgerTransaction(
        Guid id,
        TransactionType type,
        TransactionStatus status,
        string currency,
        long amount,
        string idempotencyKey,
        Guid? initiatedBy,
        DateTimeOffset? completedAt,
        string? note,
        string? providerReference) : base(id)
    {
        Type = type;
        Status = status;
        Currency = currency;
        Amount = amount;
        IdempotencyKey = idempotencyKey;
        InitiatedBy = initiatedBy;
        CompletedAt = completedAt;
        Note = note;
        ProviderReference = providerReference;
    }
    public static string? NormalizeNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    public static Result<LedgerTransaction> CreateTransfer(
        Account from,
        Account to,
        Money amount,
        string idempotencyKey,
        Guid initiatedBy,
        DateTimeOffset now,
        string? note = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount <= 0)
        {
            return LedgerErrors.InvalidAmount;
        }
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return LedgerErrors.InvalidIdempotencyKey;
        }
        if (initiatedBy == Guid.Empty)
        {
            return LedgerErrors.InvalidInitiator;
        }
        var normalizedNote = NormalizeNote(note);
        if (normalizedNote?.Length > MaxNoteLength)
        {
            return LedgerErrors.InvalidNote;
        }
        if (from == to)
        {
            return LedgerErrors.SameAccount;
        }
        if (from.IsSystem || to.IsSystem)
        {
            return LedgerErrors.SystemAccountNotAllowed;
        }
        if (from.Currency != to.Currency || amount.Currency != from.Currency)
        {
            return LedgerErrors.CurrencyMismatch;
        }
        var debitCheck = from.CanApply(EntryDirection.Debit, amount);
        if (debitCheck.IsFailure)
        {
            return debitCheck.Error;
        }
        var creditCheck = to.CanApply(EntryDirection.Credit, amount);
        if (creditCheck.IsFailure)
        {
            return creditCheck.Error;
        }
        from.Apply(EntryDirection.Debit, amount);
        to.Apply(EntryDirection.Credit, amount);
        var transaction = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Transfer, TransactionStatus.Completed, amount.Currency, amount.Amount, idempotencyKey, initiatedBy, now, normalizedNote, providerReference: null);
        transaction._entries.Add(Entry.Create(transaction.Id, from.Id, EntryDirection.Debit, amount.Amount));
        transaction._entries.Add(Entry.Create(transaction.Id, to.Id, EntryDirection.Credit, amount.Amount));
        transaction.EnsureBalanced();
        return transaction;
    }

    public static Result<LedgerTransaction> CreateDeposit(
        Account cashAccount,
        Account walletAccount,
        Money amount,
        string providerReference,
        string idempotencyKey,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cashAccount);
        ArgumentNullException.ThrowIfNull(walletAccount);
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount <= 0)
        {
            return LedgerErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(providerReference) || providerReference.Length > MaxProviderReferenceLength)
        {
            return LedgerErrors.InvalidProviderReference;
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return LedgerErrors.InvalidIdempotencyKey;
        }
        if (!cashAccount.IsSystem || walletAccount.IsSystem)
        {
            return LedgerErrors.InvalidDepositAccounts;
        }
        if (cashAccount.Currency != walletAccount.Currency || amount.Currency != cashAccount.Currency)
        {
            return LedgerErrors.CurrencyMismatch;
        }
        var debitCheck = cashAccount.CanApply(EntryDirection.Debit, amount);
        if (debitCheck.IsFailure)
        {
            return debitCheck.Error;
        }
        var creditCheck = walletAccount.CanApply(EntryDirection.Credit, amount);
        if (creditCheck.IsFailure)
        {
            return creditCheck.Error;
        }
        cashAccount.Apply(EntryDirection.Debit, amount);
        walletAccount.Apply(EntryDirection.Credit, amount);
        var transaction = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Deposit, TransactionStatus.Completed, amount.Currency, amount.Amount, idempotencyKey, null, now, null, providerReference);
        transaction._entries.Add(Entry.Create(transaction.Id, cashAccount.Id, EntryDirection.Debit, amount.Amount));
        transaction._entries.Add(Entry.Create(transaction.Id, walletAccount.Id, EntryDirection.Credit, amount.Amount));
        transaction.EnsureBalanced();
        return transaction;
    }

    public static Result<LedgerTransaction> CreateWithdrawal(
        Account walletAccount,
        Account cashAccount,
        Money amount,
        string idempotencyKey,
        Guid initiatedBy)
    {
        ArgumentNullException.ThrowIfNull(walletAccount);
        ArgumentNullException.ThrowIfNull(cashAccount);
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount <= 0)
        {
            return LedgerErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return LedgerErrors.InvalidIdempotencyKey;
        }

        if (initiatedBy == Guid.Empty)
        {
            return LedgerErrors.InvalidInitiator;
        }

        if (walletAccount.IsSystem || !cashAccount.IsSystem)
        {
            return LedgerErrors.InvalidWithdrawalAccounts;
        }

        if (walletAccount.Currency != cashAccount.Currency || amount.Currency != walletAccount.Currency)
        {
            return LedgerErrors.CurrencyMismatch;
        }

        var debitCheck = walletAccount.CanApply(EntryDirection.Debit, amount);

        if (debitCheck.IsFailure)
        {
            return debitCheck.Error;
        }

        var creditCheck = cashAccount.CanApply(EntryDirection.Credit, amount);

        if (creditCheck.IsFailure)
        {
            return creditCheck.Error;
        }

        walletAccount.Apply(EntryDirection.Debit, amount);
        cashAccount.Apply(EntryDirection.Credit, amount);

        var transaction = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Withdrawal, TransactionStatus.Pending, amount.Currency, amount.Amount, idempotencyKey, initiatedBy, completedAt: null, note: null, providerReference: null);

        transaction._entries.Add(Entry.Create(transaction.Id, walletAccount.Id, EntryDirection.Debit, amount.Amount));
        transaction._entries.Add(Entry.Create(transaction.Id, cashAccount.Id, EntryDirection.Credit, amount.Amount));

        transaction.EnsureBalanced();

        return transaction;
    }

    public Result Complete(DateTimeOffset now)
    {
        if (Status != TransactionStatus.Pending)
        {
            return LedgerErrors.NotPending;
        }

        Status = TransactionStatus.Completed;
        CompletedAt = now;
        return Result.Success();
    }

    public Result<LedgerTransaction> ReverseWithdrawal(Account walletAccount, Account cashAccount, DateTimeOffset now)
    {
        if (Status != TransactionStatus.Pending)
        {
            return LedgerErrors.NotPending;
        }

        if (!HasEntry(walletAccount, EntryDirection.Debit) || !HasEntry(cashAccount, EntryDirection.Credit))
        {
            return LedgerErrors.InvalidReversalAccounts;
        }

        var amount = Money.Create(Amount, Currency).Value;

        var debitCheck = cashAccount.CanApply(EntryDirection.Debit, amount);

        if (debitCheck.IsFailure)
        {
            return debitCheck.Error;
        }

        var creditCheck = walletAccount.CanApply(EntryDirection.Credit, amount);

        if (creditCheck.IsFailure)
        {
            return creditCheck.Error;
        }

        cashAccount.Apply(EntryDirection.Debit, amount);
        walletAccount.Apply(EntryDirection.Credit, amount);

        var reversal = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Reversal, TransactionStatus.Completed, amount.Currency, amount.Amount, idempotencyKey: Id.ToString(), initiatedBy: null, completedAt: now, note: null, providerReference: null);
        reversal.ReversesTransactionId = Id;

        reversal._entries.Add(Entry.Create(reversal.Id, cashAccount.Id, EntryDirection.Debit, amount.Amount));
        reversal._entries.Add(Entry.Create(reversal.Id, walletAccount.Id, EntryDirection.Credit, amount.Amount));
        reversal.EnsureBalanced();

        Status = TransactionStatus.Reversed;
        return reversal;
    }

    public Result<LedgerTransaction> ReverseTransfer(
        Account senderAccount,
        Account recipientAccount,
        Account? fraudLossAccount,
        DateTimeOffset now)
    {
        if (Type != TransactionType.Transfer)
        {
            return LedgerErrors.NotReversible;
        }

        if (Status == TransactionStatus.Reversed)
        {
            return LedgerErrors.AlreadyReversed;
        }

        if (Status != TransactionStatus.Completed)
        {
            return LedgerErrors.NotReversible;
        }

        if (!HasEntry(senderAccount, EntryDirection.Debit) || !HasEntry(recipientAccount, EntryDirection.Credit))
        {
            return LedgerErrors.InvalidReversalAccounts;
        }

        if (fraudLossAccount is not null && (!fraudLossAccount.IsSystem || fraudLossAccount.Currency != Currency))
        {
            return LedgerErrors.InvalidReversalAccounts;
        }

        var taken = Math.Min(recipientAccount.Balance, Amount);
        var shortfall = Amount - taken;
        if (shortfall > 0 && fraudLossAccount is null)
        {
            return LedgerErrors.RecipientBalanceTooLow;
        }

        var reversal = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Reversal, TransactionStatus.Completed, Currency, Amount, idempotencyKey: Id.ToString(), initiatedBy: null, completedAt: now, note: null, providerReference: null);
        reversal.ReversesTransactionId = Id;

        if (taken > 0)
        {
            recipientAccount.Apply(EntryDirection.Debit, Money.Create(taken, Currency).Value);
            reversal._entries.Add(Entry.Create(reversal.Id, recipientAccount.Id, EntryDirection.Debit, taken));
        }

        if (shortfall > 0 && fraudLossAccount is not null)
        {
            fraudLossAccount.Apply(EntryDirection.Debit, Money.Create(shortfall, Currency).Value);
            reversal._entries.Add(Entry.Create(reversal.Id, fraudLossAccount.Id, EntryDirection.Debit, shortfall));
        }

        senderAccount.Apply(EntryDirection.Credit, Money.Create(Amount, Currency).Value);
        reversal._entries.Add(Entry.Create(reversal.Id, senderAccount.Id, EntryDirection.Credit, Amount));

        reversal.EnsureBalanced();
        Status = TransactionStatus.Reversed;
        return reversal;
    }

    private bool HasEntry(Account account, EntryDirection direction) =>
        _entries.Any(e => e.AccountId == account.Id && e.Direction == direction);

    private void EnsureBalanced()
    {
        var debits = _entries.Where(e => e.Direction == EntryDirection.Debit).Sum(e => e.Amount);
        var credits = _entries.Where(e => e.Direction == EntryDirection.Credit).Sum(e => e.Amount);

        if (debits != credits)
        {
            throw new InvalidOperationException($"Ledger transaction {Id} is unbalanced: debits {debits}, credits {credits}.");
        }
    }
}
