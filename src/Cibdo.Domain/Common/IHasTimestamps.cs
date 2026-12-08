namespace Cibdo.Domain.Common;

public interface IHasTimestamps : IHasCreatedAt
{
    DateTimeOffset? UpdatedAt { get; }
}
