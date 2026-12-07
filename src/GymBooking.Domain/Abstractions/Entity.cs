namespace GymBooking.Domain.Abstractions;

/// <summary>
/// An object defined by its identity rather than its attributes. Two entities are equal when
/// they are of the same type and have the same id.
/// </summary>
/// <typeparam name="TId">A strongly typed id, for example <c>readonly record struct MemberId(Guid Value)</c>.</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IEquatable<TId>
{
    protected Entity(TId id)
    {
        Id = id;
    }

    /// <summary>For the ORM only: materialization sets <see cref="Id"/> afterwards.</summary>
    protected Entity()
    {
    }

    public TId Id { get; private init; }

    public bool Equals(Entity<TId>? other) =>
        other is not null
        && other.GetType() == GetType()
        && other.Id.Equals(Id);

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !(left == right);
}