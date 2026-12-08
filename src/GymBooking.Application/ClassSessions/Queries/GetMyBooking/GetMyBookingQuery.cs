using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Members;

namespace GymBooking.Application.ClassSessions.Queries.GetMyBooking;

/// <summary>
/// A member's own booking, with their place on the waitlist. Another member's booking is
/// reported as not found, so booking ids cannot be probed.
/// </summary>
public sealed record GetMyBookingQuery(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId) : IQuery<BookingResponse>;

/// <summary>A booking as its member sees it. <c>WaitlistPosition</c> is 1 for the next member to get a seat, and null unless waitlisted.</summary>
public sealed record BookingResponse(
    Guid Id,
    Guid ClassSessionId,
    BookingStatus Status,
    int? WaitlistPosition,
    DateTimeOffset BookedAtUtc);