using Cibdo.Domain.Tiers;
using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.IntegrationTests.Persistence;

public sealed class DatabaseTransactionTests
{
    private readonly ApiFixture _api;

    public DatabaseTransactionTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task CommitAsync_AfterSave_KeepsTheChanges()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var tier = Tier.Create($"Test {Guid.NewGuid():N}").Value;

        await using (var dbContext = _api.CreateDbContext())
        {
            await using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);
            dbContext.Tiers.Add(tier);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await using var checkContext = _api.CreateDbContext();
        Assert.True(await checkContext.Tiers.AnyAsync(t => t.Id == tier.Id, cancellationToken));
    }

    [Fact]
    public async Task DisposeAsync_WithoutCommit_RollsBackTheChanges()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var tier = Tier.Create($"Test {Guid.NewGuid():N}").Value;

        await using (var dbContext = _api.CreateDbContext())
        {
            await using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);
            dbContext.Tiers.Add(tier);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await using var checkContext = _api.CreateDbContext();
        Assert.False(await checkContext.Tiers.AnyAsync(t => t.Id == tier.Id, cancellationToken));
    }

    [Fact]
    public async Task DisposeAsync_WithoutCommit_AlsoRollsBackExecuteUpdate()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var tier = Tier.Create($"Test {Guid.NewGuid():N}").Value;
        await using (var setupContext = _api.CreateDbContext())
        {
            setupContext.Tiers.Add(tier);
            await setupContext.SaveChangesAsync(cancellationToken);
        }

        await using (var dbContext = _api.CreateDbContext())
        {
            await using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);
            await dbContext.Tiers
                .Where(t => t.Id == tier.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        await using var checkContext = _api.CreateDbContext();
        Assert.True(await checkContext.Tiers.AnyAsync(t => t.Id == tier.Id, cancellationToken));
    }
}
