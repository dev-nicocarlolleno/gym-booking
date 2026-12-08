using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Gyms;

/// <summary>
/// The booking rules a gym sets for its classes. Passed into <c>ClassSession</c> methods, so the
/// session never has to look the policy up.
/// </summary>
public sealed record BookingPolicy
{
    public const int MaxWaitlistLimit = 200;

    /// <summary>Booking opens 7 days ahead, late cancellation 2 hours before, check-in from 30 minutes before to 15 after, waitlist of 10.</summary>
    public static readonly BookingPolicy Default = new(
        bookingWindow: TimeSpan.FromDays(7),
        cancellationCutoff: TimeSpan.FromHours(2),
        checkInOpensBefore: TimeSpan.FromMinutes(30),
        checkInClosesAfter: TimeSpan.FromMinutes(15),
        maxWaitlistSize: 10);

    private BookingPolicy(
        TimeSpan bookingWindow,
        TimeSpan cancellationCutoff,
        TimeSpan checkInOpensBefore,
        TimeSpan checkInClosesAfter,
        int maxWaitlistSize)
    {
        BookingWindow = bookingWindow;
        CancellationCutoff = cancellationCutoff;
        CheckInOpensBefore = checkInOpensBefore;
        CheckInClosesAfter = checkInClosesAfter;
        MaxWaitlistSize = maxWaitlistSize;
    }

    /// <summary>How long before the start booking opens.</summary>
    public TimeSpan BookingWindow { get; }

    /// <summary>Cancelling a confirmed seat closer to the start than this counts as a late cancellation.</summary>
    public TimeSpan CancellationCutoff { get; }

    public TimeSpan CheckInOpensBefore { get; }

    public TimeSpan CheckInClosesAfter { get; }

    /// <summary>How many members can wait for a seat. Zero turns the waitlist off.</summary>
    public int MaxWaitlistSize { get; }

    public static Result<BookingPolicy> Create(
        TimeSpan bookingWindow,
        TimeSpan cancellationCutoff,
        TimeSpan checkInOpensBefore,
        TimeSpan checkInClosesAfter,
        int maxWaitlistSize)
    {
        if (bookingWindow <= TimeSpan.Zero)
        {
            return GymErrors.InvalidBookingWindow;
        }

        if (cancellationCutoff < TimeSpan.Zero || cancellationCutoff >= bookingWindow)
        {
            return GymErrors.InvalidCancellationCutoff;
        }

        if (checkInOpensBefore < TimeSpan.Zero || checkInClosesAfter < TimeSpan.Zero)
        {
            return GymErrors.InvalidCheckInWindow;
        }

        if (maxWaitlistSize is < 0 or > MaxWaitlistLimit)
        {
            return GymErrors.InvalidMaxWaitlistSize;
        }

        return new BookingPolicy(bookingWindow, cancellationCutoff, checkInOpensBefore, checkInClosesAfter, maxWaitlistSize);
    }

    public bool IsBookingOpen(DateTimeOffset sessionStartUtc, DateTimeOffset now) =>
        now >= sessionStartUtc - BookingWindow;

    /// <summary>
    /// True once the cancellation cutoff has passed. Cancelling a seat now is a late cancellation,
    /// and a seat given to a waitlisted member now is short notice.
    /// </summary>
    public bool IsPastCancellationCutoff(DateTimeOffset sessionStartUtc, DateTimeOffset now) =>
        now > sessionStartUtc - CancellationCutoff;

    public bool IsCheckInOpen(DateTimeOffset sessionStartUtc, DateTimeOffset now) =>
        now >= sessionStartUtc - CheckInOpensBefore && now <= sessionStartUtc + CheckInClosesAfter;
}