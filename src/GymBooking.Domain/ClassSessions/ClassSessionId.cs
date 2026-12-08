namespace GymBooking.Domain.ClassSessions;

public readonly record struct ClassSessionId(Guid Value)
{
    public static ClassSessionId New() => new(Guid.CreateVersion7());
}