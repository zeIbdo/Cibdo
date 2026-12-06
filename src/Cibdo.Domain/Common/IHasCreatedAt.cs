namespace Cibdo.Domain.Common;

public interface IHasCreatedAt
{
    DateTimeOffset CreatedAt { get; }
}
