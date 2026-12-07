using System.Diagnostics.CodeAnalysis;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Reacts to a domain event after the change that raised it has been committed (via the outbox).
/// Delivery is at least once, so implementations must be idempotent.
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Domain event handler is the standard DDD term; this is not a .NET event delegate.")]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}