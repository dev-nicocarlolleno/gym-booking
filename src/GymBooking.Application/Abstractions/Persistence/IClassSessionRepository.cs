using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.Abstractions.Persistence;

/// <summary>Loads and adds class sessions, always with their bookings. Changes are saved by <see cref="IUnitOfWork"/>.</summary>
public interface IClassSessionRepository
{
    Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken);

    void Add(ClassSession classSession);
}