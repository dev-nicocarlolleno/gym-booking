namespace GymBooking.Application.Abstractions.Persistence;

/// <summary>
/// Commits every change made during one command as a single transaction (together with the
/// outbox messages for its domain events, from v0.4). Implemented in Infrastructure.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Another request changed the same data first.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Forgets every loaded and changed object, so a retried command starts from fresh data.</summary>
    void DiscardChanges();
}