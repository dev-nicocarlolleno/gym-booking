using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.ClassSessions;

/// <summary>When a class runs, stored in UTC. The end is always after the start.</summary>
public sealed record TimeSlot
{
    private TimeSlot(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateTimeOffset StartUtc { get; }

    public DateTimeOffset EndUtc { get; }

    public TimeSpan Duration => EndUtc - StartUtc;

    public static Result<TimeSlot> Create(DateTimeOffset start, DateTimeOffset end) =>
        end <= start
            ? ClassSessionErrors.InvalidTimeSlot
            : new TimeSlot(start.ToUniversalTime(), end.ToUniversalTime());
}