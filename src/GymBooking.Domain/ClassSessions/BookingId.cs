namespace GymBooking.Domain.ClassSessions;

public readonly record struct BookingId(Guid Value)
{
    public static BookingId New() => new(Guid.CreateVersion7());
}