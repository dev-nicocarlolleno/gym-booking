namespace GymBooking.Domain.Abstractions;

/// <summary>Lets infrastructure collect and clear events without knowing the aggregate's id type.</summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}

/// <summary>
/// The entry point and consistency boundary of an aggregate. Outside code changes the aggregate
/// only through the root's methods, and other aggregates reference it by id only.
/// The root records domain events; the outbox stores them in the same transaction as the change.
/// </summary>
/// <typeparam name="TId">The aggregate's strongly typed id.</typeparam>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    /// <summary>For the ORM only.</summary>
    protected AggregateRoot()
    {
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }
}