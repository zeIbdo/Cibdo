using Cibdo.Domain.Audit;

namespace Cibdo.Infrastructure.Persistence.Repositories;

public sealed class AuditEntryRepository : IAuditEntryRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AuditEntryRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(AuditEntry entry) => _dbContext.AuditEntries.Add(entry);
}
