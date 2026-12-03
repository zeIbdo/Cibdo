namespace Cibdo.Domain.Common;

public abstract class Entity<TId> where TId : notnull
{
    public TId Id { get; private set; }
    protected Entity()
    {
        Id = default!;
    }
    protected Entity(TId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        Id = id;

    }
    public override bool Equals(object? obj)
    {
        if (obj is not Entity<TId> other)
        {
            return false;
        }
        if (other.GetType() != GetType())
        {
            return false;
        }
        return other.Id.Equals(Id);
    }
    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right)
    {
        if (left is null)
        {
            return right is null;
        }
        return left.Equals(right);
    }
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right)
    {
        return !(left == right);
    }
}
