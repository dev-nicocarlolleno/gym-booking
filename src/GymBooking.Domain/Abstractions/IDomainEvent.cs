namespace GymBooking.Domain.Abstractions;

/// <summary>Something that happened in the domain that other parts of the system may react to.</summary>
public interface IDomainEvent
{
    /// <summary>Unique id, used by handlers to stay idempotent under at-least-once delivery.</summary>
    Guid EventId { get; }

    DateTimeOffset OccurredAtUtc { get; }
}

/// <summary>Base record for domain events. The time is passed in, so the domain never reads a clock.</summary>
/// <param name="OccurredAtUtc">When the event happened, from the caller's <see cref="TimeProvider"/>.</param>
public abstract record DomainEvent(DateTimeOffset OccurredAtUtc) : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
}