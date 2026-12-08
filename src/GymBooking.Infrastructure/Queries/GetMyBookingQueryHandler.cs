using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.ClassSessions.Queries.GetMyBooking;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Queries;

internal sealed class GetMyBookingQueryHandler(GymBookingDbContext db) : IQueryHandler<GetMyBookingQuery, BookingResponse>
{
    public async Task<Result<BookingResponse>> HandleAsync(GetMyBookingQuery query, CancellationToken cancellationToken)
    {
        // The waitlist is served in booking order, so the position is the number of waitlisted
        // bookings made before this one, plus one.
        var row = await db.ClassSessions.AsNoTracking()
            .Where(session => session.Id == query.ClassSessionId)
            .SelectMany(session => session.Bookings
                .Where(booking => booking.Id == query.BookingId && booking.MemberId == query.MemberId)
                .Select(booking => new
                {
                    booking.Id,
                    booking.Status,
                    booking.BookedAtUtc,
                    WaitlistedAhead = session.Bookings.Count(other => other.Status == BookingStatus.Waitlisted && other.Sequence < booking.Sequence),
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