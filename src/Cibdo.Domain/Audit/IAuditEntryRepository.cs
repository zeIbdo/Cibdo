namespace Cibdo.Domain.Audit;

public interface IAuditEntryRepository
{
    void Add(AuditEntry entry);
}
