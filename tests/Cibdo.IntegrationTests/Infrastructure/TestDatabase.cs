using Microsoft.EntityFrameworkCore;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class TestDatabase
{
    public static async Task DepositAsync(
        ApiFixture api,
        Guid userId,
        string currency,
        long amount,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        await using var dbContext = api.CreateDbContext();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var userAccountId = await dbContext.Accounts
            .Where(a => a.Currency == currency && dbContext.Wallets.Any(w => w.Id == a.WalletId && w.UserId == userId))
            .Select(a => a.Id)
            .SingleAsync(cancellationToken);
        var cashAccountCode = $"cash-{currency}";
        var cashAccountId = await dbContext.Accounts
            .Where(a => a.Code == cashAccountCode)
            .Select(a => a.Id)
            .SingleAsync(cancellationToken);

        var transactionId = Guid.CreateVersion7();
        var idempotencyKey = transactionId.ToString();
        var providerReference = $"test-{transactionId}";
        var now = DateTimeOffset.UtcNow;

        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO ledger_transactions
                (id, created_at, status, type, currency, amount, idempotency_key, initiated_by, provider_reference, reverses_transaction_id, failure_code, completed_at)
            VALUES
                ({transactionId}, {now}, 'Completed', 'Deposit', {currency}, {amount}, {idempotencyKey}, NULL, {providerReference}, NULL, NULL, {now})
            """,
            cancellationToken);
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO entries (id, created_at, transaction_id, account_id, direction, amount)
            VALUES
                ({Guid.CreateVersion7()}, {now}, {transactionId}, {cashAccountId}, 'Debit', {amount}),
                ({Guid.CreateVersion7()}, {now}, {transactionId}, {userAccountId}, 'Credit', {amount})
            """,
            cancellationToken);
        await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE accounts SET balance = balance + {amount} WHERE id IN ({cashAccountId}, {userAccountId})",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public static async Task RemoveAdminRoleAsync(ApiFixture api, Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        await using var dbContext = api.CreateDbContext();
        await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE users SET role = 'User' WHERE id = {userId}",
            cancellationToken);
    }

    public static async Task FreezeWalletAsync(ApiFixture api, Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        await using var dbContext = api.CreateDbContext();
        await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE wallets SET status = 'Frozen' WHERE user_id = {userId}",
            cancellationToken);
    }
}
