using Cibdo.Application.Transactions;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class TransactionQueries : ITransactionQueries
{
    private readonly ApplicationDbContext _dbContext;

    public TransactionQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TransactionHistoryRow>> GetHistoryAsync(
        TransactionHistoryFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var query =
            from entry in _dbContext.Set<Entry>().AsNoTracking()
            join account in _dbContext.Accounts on entry.AccountId equals account.Id
            join wallet in _dbContext.Wallets on account.WalletId equals (Guid?)wallet.Id
            join transaction in _dbContext.LedgerTransactions on entry.TransactionId equals transaction.Id
            where wallet.UserId == filter.UserId
            select new
            {
                EntryId = entry.Id,
                entry.CreatedAt,
                entry.TransactionId,
                transaction.Type,
                entry.Direction,
                entry.Amount,
                account.Currency,
                transaction.Note,
                transaction.Status
            };

        if (filter.Currency is not null)
        {
            query = query.Where(x => x.Currency == filter.Currency);
        }

        if (filter.Direction is { } direction)
        {
            query = query.Where(x => x.Direction == direction);
        }

        if (filter.Type is { } type)
        {
            query = query.Where(x => x.Type == type);
        }

        if (filter.From is { } fromTime)
        {
            query = query.Where(x => x.CreatedAt >= fromTime);
        }

        if (filter.To is { } toTime)
        {
            query = query.Where(x => x.CreatedAt < toTime);
        }

        if (filter.After is { } after)
        {
            query = query.Where(x => EF.Functions.LessThan(
                ValueTuple.Create(x.CreatedAt, x.EntryId),
                ValueTuple.Create(after.CreatedAt, after.EntryId)));
        }

        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.EntryId)
            .Take(filter.Take)
            .ToListAsync(cancellationToken);

        var transactionIds = rows.Select(row => row.TransactionId).Distinct().ToList();

        var parties = await (
            from entry in _dbContext.Set<Entry>().AsNoTracking()
            join account in _dbContext.Accounts on entry.AccountId equals account.Id
            join wallet in _dbContext.Wallets on account.WalletId equals (Guid?)wallet.Id
            join user in _dbContext.Users on wallet.UserId equals user.Id
            where transactionIds.Contains(entry.TransactionId)
            select new { EntryId = entry.Id, entry.TransactionId, user.Username })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new TransactionHistoryRow(
                new HistoryCursor(row.CreatedAt, row.EntryId),
                new TransactionHistoryItem(
                    row.TransactionId,
                    row.Type.ToString(),
                    row.Direction == EntryDirection.Credit ? TransactionFilters.In : TransactionFilters.Out,
                    row.Amount,
                    row.Currency,
                    parties.FirstOrDefault(party => party.TransactionId == row.TransactionId && party.EntryId != row.EntryId)?.Username,
                    row.Note,
                    row.Status.ToString(),
                    row.CreatedAt)))
            .ToList();
    }

    public async Task<TransferDetails?> GetTransferAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        var transfer = await _dbContext.LedgerTransactions
            .AsNoTracking()
            .Where(t => t.Id == transferId && t.Type == TransactionType.Transfer)
            .Select(t => new { t.Id, t.Currency, t.Amount, t.Note, t.Status, t.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (transfer is null)
        {
            return null;
        }

        var parties = await (
            from entry in _dbContext.Set<Entry>().AsNoTracking()
            join account in _dbContext.Accounts on entry.AccountId equals account.Id
            join wallet in _dbContext.Wallets on account.WalletId equals (Guid?)wallet.Id
            join user in _dbContext.Users on wallet.UserId equals user.Id
            where entry.TransactionId == transferId
            select new { entry.Direction, UserId = user.Id, user.Username })
            .ToListAsync(cancellationToken);

        var sender = parties.Single(party => party.Direction == EntryDirection.Debit);
        var recipient = parties.Single(party => party.Direction == EntryDirection.Credit);

        return new TransferDetails(
            transfer.Id,
            sender.UserId,
            sender.Username,
            recipient.UserId,
            recipient.Username,
            transfer.Currency,
            transfer.Amount,
            transfer.Note,
            transfer.Status.ToString(),
            transfer.CreatedAt);
    }
}
