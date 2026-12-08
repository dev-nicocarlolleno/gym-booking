using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Persistence;

public static class PersistenceErrors
{
    public static readonly Error ConcurrencyConflict = Error.Conflict(
        "Persistence.ConcurrencyConflict", "Someone else changed this at the same moment. Please try again.");
}