using Cibdo.Domain.Common;

namespace Cibdo.Domain.Ledger;

public sealed class Entry : Entity<Guid>, IHasCreatedAt
{
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid TransactionId { get; private set; }
    public Guid AccountId { get; private set; }
    public EntryDirection Direction { get; private set; }
    public long Amount { get; private set; }

    private Entry()
    {
    }

    private Entry(Guid id, Guid transactionId, Guid accountId, EntryDirection direction, long amount) : base(id)
    {
        TransactionId = transactionId;
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
    }

    // Only LedgerTransaction creates entries, after it has validated everything.
    // Bad input here means a bug in the domain, so it throws instead of returning a Result.
    internal static Entry Create(Guid transactionId, Guid accountId, EntryDirection direction, long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return new Entry(Guid.CreateVersion7(), transactionId, accountId, direction, amount);
    }
}
