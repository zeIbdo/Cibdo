using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;

namespace Cibdo.Domain.Ledger;

public sealed class LedgerTransaction : Entity<Guid>, IHasCreatedAt
{
    public const int MaxIdempotencyKeyLength = 100;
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
        DateTimeOffset? completedAt) : base(id)
    {
        Type = type;
        Status = status;
        Currency = currency;
        Amount = amount;
        IdempotencyKey = idempotencyKey;
        InitiatedBy = initiatedBy;
        CompletedAt = completedAt;
    }
    public static Result<LedgerTransaction> CreateTransfer(Account from, Account to, Money amount, string idempotencyKey, Guid initiatedBy, DateTimeOffset now)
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
        var transaction = new LedgerTransaction(Guid.CreateVersion7(), TransactionType.Transfer, TransactionStatus.Completed, amount.Currency, amount.Amount, idempotencyKey, initiatedBy, now);
        transaction._entries.Add(Entry.Create(transaction.Id, from.Id, EntryDirection.Debit, amount.Amount));
        transaction._entries.Add(Entry.Create(transaction.Id, to.Id, EntryDirection.Credit, amount.Amount));
        transaction.EnsureBalanced();
        return transaction;
    }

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
