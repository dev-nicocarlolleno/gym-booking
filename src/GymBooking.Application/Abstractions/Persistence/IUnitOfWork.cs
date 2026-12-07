namespace GymBooking.Application.Abstractions.Persistence;

/// <summary>
/// Commits every change made during one command as a single transaction,
/// together with the outbox messages for the domain events it raised.
/// Implemented in Infrastructure.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}