using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.ClassSessions.Queries.GetMyBooking;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Members;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Queries;

internal sealed class GetMyBookingQueryHandler(GymBookingDbContext db) : IQueryHandler<GetMyBookingQuery, BookingResponse>
{
    public async Task<Result<BookingResponse>> HandleAsync(GetMyBookingQuery query, CancellationToken cancellationToken)
    {
        // The waitlist is served in booking order, but ClassSession.PromoteFromWaitlist skips members
        // who may not book (Member.CanBookAt, and same gym). So the position counts only eligible
        // members booked earlier, plus one. The rule is repeated here in SQL so the read model never
        // loads aggregates; keep the two in step.
        var row = await db.ClassSessions.AsNoTracking()
            .Where(session => session.Id == query.ClassSessionId)
            .SelectMany(session => session.Bookings
                .Where(booking => booking.Id == query.BookingId && booking.MemberId == query.MemberId)
                .Select(booking => new
                {
                    booking.Id,
                    booking.Status,
                    booking.BookedAtUtc,
                    WaitlistedAhead = session.Bookings.Count(other =>
                        other.Status == BookingStatus.Waitlisted
                        && other.Sequence < booking.Sequence
                        && db.Members.Any(member =>
                            member.Id == other.MemberId
                            && member.GymId == session.GymId
                            && member.Status == MemberStatus.Active
                            && member.Membership.ValidFromUtc <= session.TimeSlot.StartUtc
                            && session.TimeSlot.StartUtc < member.Membership.ValidUntilUtc)),
                }))
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return ClassSessionErrors.BookingNotFound;
        }

        return new BookingResponse(
            row.Id.Value,
            query.ClassSessionId.Value,
            row.Status,
            row.Status == BookingStatus.Waitlisted ? row.WaitlistedAhead + 1 : null,
            row.BookedAtUtc);
    }
}