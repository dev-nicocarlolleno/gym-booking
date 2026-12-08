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

    /// <summary>For EF Core only. The ORM sets every property and loads the bookings after construction.</summary>
    private ClassSession()
    {
        Title = null!;
        InstructorName = null!;
        TimeSlot = null!;
        Capacity = null!;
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
    /// The gym supplies the booking policy, so only this session's own rules can apply.
    /// </summary>
    public Result<BookingId> Book(Member member, Gym gym, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(member);
        var policy = PolicyOf(gym);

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
    /// policy's cutoff is a late cancellation. A freed seat goes to the first waitlisted member who
    /// can still book; <paramref name="waitlistedMembers"/> lets the session check that, and members
    /// missing from it are treated as unable to book.
    /// </summary>
    public Result CancelBooking(BookingId bookingId, Gym gym, IEnumerable<Member> waitlistedMembers, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(waitlistedMembers);
        var policy = PolicyOf(gym);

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
        var isLate = freesSeat && policy.IsPastCancellationCutoff(TimeSlot.StartUtc, now);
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
            PromoteFromWaitlist(policy, waitlistedMembers, now);
        }

        UpdatedAtUtc = now;
        return Result.Success();
    }

    /// <summary>Checks a member in. Only a confirmed booking, inside the policy's check-in window and before the class ends.</summary>
    public Result CheckIn(BookingId bookingId, Gym gym, DateTimeOffset now)
    {
        var policy = PolicyOf(gym);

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

        if (!policy.IsCheckInOpen(TimeSlot.StartUtc, now) || now >= TimeSlot.EndUtc)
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
    /// and anyone still on the waitlist expires. A no-show is not recorded against a member who was
    /// promoted on short notice.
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

                if (!booking.PromotedOnShortNotice)
                {
                    Raise(new NoShowRecorded(Id, booking.Id, booking.MemberId, now));
                }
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

    /// <summary>
    /// Cancels the whole session before it starts. Every seat and waitlist place is cancelled, never
    /// as late. Once the class has started, members may already be checked in, so it can no longer
    /// be cancelled.
    /// </summary>
    public Result Cancel(string reason, DateTimeOffset now)
    {
        if (Status != ClassSessionStatus.Scheduled)
        {
            return ClassSessionErrors.NotScheduled;
        }

        if (now >= TimeSlot.StartUtc)
        {
            return ClassSessionErrors.AlreadyStarted;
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
        // Worked out from the bookings themselves, so it stays correct after loading from the database.
        var sequence = _bookings.Count == 0 ? 1 : _bookings.Max(booking => booking.Sequence) + 1;
        var booking = Booking.Create(memberId, status, sequence, now);
        _bookings.Add(booking);
        UpdatedAtUtc = now;

        return booking;
    }

    private void PromoteFromWaitlist(BookingPolicy policy, IEnumerable<Member> waitlistedMembers, DateTimeOffset now)
    {
        var eligible = waitlistedMembers
            .Where(member => member.GymId == GymId && member.CanBookAt(TimeSlot.StartUtc))
            .Select(member => member.Id)
            .ToHashSet();

        // Members who were suspended or whose membership lapsed keep their place but are skipped.
        var next = _bookings
            .Where(booking => booking.Status == BookingStatus.Waitlisted && eligible.Contains(booking.MemberId))
            .MinBy(booking => booking.Sequence);

        if (next is null)
        {
            return;
        }

        var onShortNotice = policy.IsPastCancellationCutoff(TimeSlot.StartUtc, now);
        next.Promote(onShortNotice, now);
        Raise(new WaitlistedMemberPromoted(Id, next.Id, next.MemberId, onShortNotice, now));
    }

    private BookingPolicy PolicyOf(Gym gym)
    {
        ArgumentNullException.ThrowIfNull(gym);

        // Passing another gym is a bug in the caller, not an expected failure.
        if (gym.Id != GymId)
        {
            throw new ArgumentException("The gym does not own this class session.", nameof(gym));
        }

        return gym.BookingPolicy;
    }

    private Booking? FindBooking(BookingId bookingId) =>
        _bookings.Find(booking => booking.Id == bookingId);
}