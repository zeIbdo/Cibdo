namespace Cibdo.Domain.Common;

public interface IHasTimestamps
{
    DateTimeOffset CreatedAt { get; }
    DateTimeOffset? UpdatedAt { get; }
}
