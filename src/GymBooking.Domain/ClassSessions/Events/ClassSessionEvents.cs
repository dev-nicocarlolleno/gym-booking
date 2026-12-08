using GymBooking.Domain.Abstractions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Domain.ClassSessions.Events;

public sealed record ClassSessionScheduled(ClassSessionId ClassSessionId, GymId GymId, DateTimeOffset StartUtc, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record BookingConfirmed(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record MemberWaitlisted(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, int Position, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record BookingCancelled(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, bool IsLate, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

/// <summary>Counted on the member, eventually consistent, by a handler.</summary>
public sealed record LateCancellationRecorded(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

/// <summary>
/// A seat freed up and the first eligible member on the waitlist got it. Used to notify that member.
/// <paramref name="OnShortNotice"/> is true after the cancellation cutoff.
/// </summary>
public sealed record WaitlistedMemberPromoted(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, bool OnShortNotice, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record MemberCheckedIn(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

/// <summary>Counted on the member, eventually consistent, by a handler. Not raised for short-notice promotions.</summary>
public sealed record NoShowRecorded(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record ClassSessionCompleted(ClassSessionId ClassSessionId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

/// <summary>Used to notify every member whose booking or waitlist place was cancelled.</summary>
public sealed record ClassSessionCancelled(ClassSessionId ClassSessionId, IReadOnlyList<MemberId> AffectedMemberIds, string Reason, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);