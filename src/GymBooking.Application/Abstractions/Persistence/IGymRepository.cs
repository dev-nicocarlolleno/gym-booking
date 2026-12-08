using GymBooking.Domain.Gyms;

namespace GymBooking.Application.Abstractions.Persistence;

public interface IGymRepository
{
    Task<Gym?> GetByIdAsync(GymId id, CancellationToken cancellationToken);
}