using GymBooking.Domain.Abstractions;
using GymBooking.Domain.Members;

namespace GymBooking.Domain.ClassSessions;

/// <summary>
/// A member's place in a class session: a confirmed seat or a waitlist place. A child entity of
/// <see cref="ClassSession"/>; only the session changes it, through the transitions below.
/// </summary>
public sealed class Booking : Entity<BookingId>
{
    private Booking(BookingId id, MemberId memberId, BookingStatus status, int sequence, DateTimeOffset now)
        : base(id)
    {
        MemberId = memberId;
        Status = status;
        Sequence = sequence;
        BookedAtUtc = now;
        StatusChangedAtUtc = now;
    }

    /// <summary>For EF Core only. The ORM sets every property after construction.</summary>
    private Booking()
    {
    }

    public MemberId MemberId { get; }

    public BookingStatus Status { get; private set; }

    /// <summary>Order in which bookings were made in this session. The waitlist is promoted in this order.</summary>
    public int Sequence { get; }

    public DateTimeOffset BookedAtUtc { get; }

    public DateTimeOffset StatusChangedAtUtc { get; private set; }

    /// <summary>
    /// Promoted from the waitlist after the cancellation cutoff. The member may not have seen the
    /// notice in time, so not showing up is not held against them.
    /// </summary>
    public bool PromotedOnShortNotice { get; private set; }

    /// <summary>Confirmed or waitlisted: the member is still expected or still waiting.</summary>
    public bool IsActive => Status is BookingStatus.Confirmed or BookingStatus.Waitlisted;

    /// <summary>Confirmed or checked in: the booking takes one of the session's seats.</summary>
    public bool HoldsSeat => Status is BookingStatus.Confirmed or BookingStatus.CheckedIn;

    /// <summary>The booking state machine. Every transition not listed here is invalid.</summary>
    public static bool CanTransition(BookingStatus from, BookingStatus to) => (from, to) switch
    {
        (BookingStatus.Waitlisted, BookingStatus.Confirmed or BookingStatus.Cancelled or BookingStatus.Expired) => true,
        (BookingStatus.Confirmed, BookingStatus.CheckedIn or BookingStatus.Cancelled or BookingStatus.LateCancelled or BookingStatus.NoShow) => true,
        _ => false,
    };

    internal static Booking Create(MemberId memberId, BookingStatus status, int sequence, DateTimeOffset now) =>
        new(BookingId.New(), memberId, status, sequence, now);

    internal void Promote(bool onShortNotice, DateTimeOffset now)
    {
        TransitionTo(BookingStatus.Confirmed, now);
        PromotedOnShortNotice = onShortNotice;
    }

    /// <summary>
    /// Moves the booking to <paramref name="next"/>. <see cref="ClassSession"/> checks the
    /// transition first and returns an error, so an invalid call here is a bug and throws.
    /// </summary>
    internal void TransitionTo(BookingStatus next, DateTimeOffset now)
    {
        if (!CanTransition(Status, next))
        {
            throw new InvalidOperationException($"A booking cannot move from {Status} to {next}.");
        }

        Status = next;
        StatusChangedAtUtc = now;
    }
}