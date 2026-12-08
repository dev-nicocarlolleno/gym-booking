using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions.Events;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Domain.ClassSessions;

/// <summary>
/// One scheduled run of a class, and the aggregate that guards its seats. Bookings live inside it
/// so "confirmed bookings never exceed capacity" is enforced in plain C# within one transaction,
/// and a freed seat goes to the waitlist in the same method call.
/// </summary>
public sealed class ClassSession : AggregateRoot<ClassSessionId>
{
    public const int MaxTitleLength = 100;
    public const int MaxInstructorNameLength = 100;
    public const int MaxCancellationReasonLength = 500;

    private readonly List<Booking> _bookings = [];
    private int _lastBookingSequence;

    private ClassSession(
        ClassSessionId id,
        GymId gymId,
        string title,
        string instructorName,
        TimeSlot timeSlot,
        Capacity capacity,
        DateTimeOffset now)
        : base(id)
    {
        GymId = gymId;
        Title = title;
        InstructorName = instructorName;
        TimeSlot = timeSlot;
        Capacity = capacity;
        Status = ClassSessionStatus.Scheduled;
        UpdatedAtUtc = now;
    }

    public GymId GymId { get; }

    public string Title { get; private set; }

    public string InstructorName { get; private set; }

    public TimeSlot TimeSlot { get; private set; }

    public Capacity Capacity { get; private set; }

    public ClassSessionStatus Status { get; private set; }

    public string? CancellationReason { get; private set; }

    /// <summary>
    /// Set by every change. Because the session row is updated even when only a booking changes,
    /// the database's concurrency check always covers the whole aggregate.
    /// </summary>
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();

    public int SeatsTaken => _bookings.Count(booking => booking.HoldsSeat);

    public int AvailableSeats => Capacity.Value - SeatsTaken;

    public int WaitlistCount => _bookings.Count(booking => booking.Status == BookingStatus.Waitlisted);

    public static Result<ClassSession> Schedule(
        GymId gymId,
        string title,
        string instructorName,
        TimeSlot timeSlot,
        Capacity capacity,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(timeSlot);
        ArgumentNullException.ThrowIfNull(capacity);

        var trimmedTitle = title?.Trim();
        if (string.IsNullOrEmpty(trimmedTitle) || trimmedTitle.Length > MaxTitleLength)
        {
            return ClassSessionErrors.TitleRequired;
        }

        var trimmedInstructor = instructorName?.Trim();
        if (string.IsNullOrEmpty(trimmedInstructor) || trimmedInstructor.Length > MaxInstructorNameLength)
        {
            return ClassSessionErrors.InstructorRequired;
        }

        if (timeSlot.StartUtc <= now)
        {
            return ClassSessionErrors.StartMustBeInFuture;
        }

        var session = new ClassSession(ClassSessionId.New(), gymId, trimmedTitle, trimmedInstructor, timeSlot, capacity, now);
        session.Raise(new ClassSessionScheduled(session.Id, gymId, timeSlot.StartUtc, now));

        return session;
    }

    /// <summary>
    /// Books a seat for the member, or a waitlist place when the class is full.
    /// The member is passed in for its id, gym and membership; the session keeps only the id.
    /// </summary>
    public Result<BookingId> Book(Member member, BookingPolicy policy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(policy);

        if (member.GymId != GymId)
        {
            return ClassSessionErrors.MemberFromAnotherGym;
        }

        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        if (now >= TimeSlot.StartUtc)
        {
            return ClassSessionErrors.AlreadyStarted;
        }

        if (!policy.IsBookingOpen(TimeSlot.StartUtc, now))
        {
            return ClassSessionErrors.BookingNotOpenYet;
        }

        if (!member.CanBookAt(TimeSlot.StartUtc))
        {
            return MemberErrors.CannotBook;
        }

        if (_bookings.Any(booking => booking.MemberId == member.Id && booking.IsActive))
        {
            return ClassSessionErrors.AlreadyBooked;
        }

        if (AvailableSeats > 0)
        {
            var confirmed = AddBooking(member.Id, BookingStatus.Confirmed, now);
            Raise(new BookingConfirmed(Id, confirmed.Id, member.Id, now));
            return confirmed.Id;
        }

        if (WaitlistCount < policy.MaxWaitlistSize)
        {
            var waitlisted = AddBooking(member.Id, BookingStatus.Waitlisted, now);
            Raise(new MemberWaitlisted(Id, waitlisted.Id, member.Id, WaitlistCount, now));
            return waitlisted.Id;
        }

        return ClassSessionErrors.Full;
    }

    /// <summary>
    /// Cancels a seat or waitlist place before the class starts. Cancelling a seat after the
    /// policy's cutoff is a late cancellation. A freed seat goes to the first member on the waitlist.
    /// </summary>
    public Result CancelBooking(BookingId bookingId, BookingPolicy policy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        if (now >= TimeSlot.StartUtc)
        {
            return ClassSessionErrors.AlreadyStarted;
        }

        var booking = FindBooking(bookingId);
        if (booking is null)
        {
            return ClassSessionErrors.BookingNotFound;
        }

        var freesSeat = booking.Status == BookingStatus.Confirmed;
        var isLate = freesSeat && policy.IsLateCancellation(TimeSlot.StartUtc, now);
        var next = isLate ? BookingStatus.LateCancelled : BookingStatus.Cancelled;

        if (!Booking.CanTransition(booking.Status, next))
        {
            return ClassSessionErrors.InvalidBookingTransition;
        }

        booking.TransitionTo(next, now);
        Raise(new BookingCancelled(Id, booking.Id, booking.MemberId, isLate, now));

        if (isLate)
        {
            Raise(new LateCancellationRecorded(Id, booking.Id, booking.MemberId, now));
        }

        if (freesSeat)
        {
            PromoteFromWaitlist(now);
        }

        UpdatedAtUtc = now;
        return Result.Success();
    }

    /// <summary>Checks a member in. Only a confirmed booking, and only inside the policy's check-in window.</summary>
    public Result CheckIn(BookingId bookingId, BookingPolicy policy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        var booking = FindBooking(bookingId);
        if (booking is null)
        {
            return ClassSessionErrors.BookingNotFound;
        }

        if (!Booking.CanTransition(booking.Status, BookingStatus.CheckedIn))
        {
            return ClassSessionErrors.InvalidBookingTransition;
        }

        if (!policy.IsCheckInOpen(TimeSlot.StartUtc, now))
        {
            return ClassSessionErrors.CheckInWindowClosed;
        }

        booking.TransitionTo(BookingStatus.CheckedIn, now);
        Raise(new MemberCheckedIn(Id, booking.Id, booking.MemberId, now));

        UpdatedAtUtc = now;
        return Result.Success();
    }

    /// <summary>
    /// Closes the session after it ends: confirmed bookings that never checked in become no-shows,
    /// and anyone still on the waitlist expires.
    /// </summary>
    public Result Complete(DateTimeOffset now)
    {
        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        if (now < TimeSlot.EndUtc)
        {
            return ClassSessionErrors.NotEnded;
        }

        foreach (var booking in _bookings)
        {
            if (booking.Status == BookingStatus.Confirmed)
            {
                booking.TransitionTo(BookingStatus.NoShow, now);
                Raise(new NoShowRecorded(Id, booking.Id, booking.MemberId, now));
            }
            else if (booking.Status == BookingStatus.Waitlisted)
            {
                booking.TransitionTo(BookingStatus.Expired, now);
            }
        }

        Status = ClassSessionStatus.Completed;
        Raise(new ClassSessionCompleted(Id, now));

        UpdatedAtUtc = now;
        return Result.Success();
    }

    /// <summary>Cancels the whole session before it ends. Every seat and waitlist place is cancelled, never as late.</summary>
    public Result Cancel(string reason, DateTimeOffset now)
    {
        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        if (now >= TimeSlot.EndUtc)
        {
            return ClassSessionErrors.AlreadyEnded;
        }

        var trimmedReason = reason?.Trim();
        if (string.IsNullOrEmpty(trimmedReason) || trimmedReason.Length > MaxCancellationReasonLength)
        {
            return ClassSessionErrors.CancellationReasonRequired;
        }

        var affected = _bookings.Where(booking => booking.IsActive).ToList();
        foreach (var booking in affected)
        {
            booking.TransitionTo(BookingStatus.Cancelled, now);
        }

        Status = ClassSessionStatus.Cancelled;
        CancellationReason = trimmedReason;
        Raise(new ClassSessionCancelled(Id, affected.Select(booking => booking.MemberId).ToList(), trimmedReason, now));

        UpdatedAtUtc = now;
        return Result.Success();
    }

    private Booking AddBooking(MemberId memberId, BookingStatus status, DateTimeOffset now)
    {
        var booking = Booking.Create(memberId, status, ++_lastBookingSequence, now);
        _bookings.Add(booking);
        UpdatedAtUtc = now;

        return booking;
    }

    private void PromoteFromWaitlist(DateTimeOffset now)
    {
        var next = _bookings
            .Where(booking => booking.Status == BookingStatus.Waitlisted)
            .MinBy(booking => booking.Sequence);

        if (next is null)
        {
            return;
        }

        next.TransitionTo(BookingStatus.Confirmed, now);
        Raise(new WaitlistedMemberPromoted(Id, next.Id, next.MemberId, now));
    }

    private Booking? FindBooking(BookingId bookingId) =>
        _bookings.Find(booking => booking.Id == bookingId);
}