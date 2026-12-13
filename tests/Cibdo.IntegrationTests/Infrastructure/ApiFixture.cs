using Cibdo.Infrastructure.Persistence;
using Cibdo.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    private CibdoApiFactory? _factory;

    public CibdoApiFactory Factory => _factory ?? throw new InvalidOperationException("The fixture has not been initialized.");

    public string ConnectionString => _postgres.GetConnectionString();

    public CibdoApiFactory CreateFactory(TimeProvider timeProvider) => new(ConnectionString, timeProvider);

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ApplicationDbContext(options);
    }

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await _postgres.StartAsync(cancellationToken);
        await ApplyMigrationsAsync(cancellationToken);

        _factory = new CibdoApiFactory(ConnectionString);
        _ = _factory.Server;
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    private async Task ApplyMigrationsAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
