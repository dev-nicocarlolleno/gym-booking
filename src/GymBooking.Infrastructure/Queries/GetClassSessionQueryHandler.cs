using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.ClassSessions.Queries.GetClassSession;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Queries;

/// <summary>Projects straight to the DTO: no aggregate is loaded or tracked.</summary>
internal sealed class GetClassSessionQueryHandler(GymBookingDbContext db) : IQueryHandler<GetClassSessionQuery, ClassSessionResponse>
{
    public async Task<Result<ClassSessionResponse>> HandleAsync(GetClassSessionQuery query, CancellationToken cancellationToken)
    {
        var row = await db.ClassSessions.AsNoTracking()
            .Where(session => session.Id == query.ClassSessionId)
            .Select(session => new
            {
                session.Id,
                session.GymId,
                session.Title,
                session.InstructorName,
                session.TimeSlot.StartUtc,
                session.TimeSlot.EndUtc,
                session.Capacity,
                session.Status,
                session.CancellationReason,
                SeatsTaken = session.Bookings.Count(booking => booking.Status == BookingStatus.Confirmed || booking.Status == BookingStatus.CheckedIn),
                WaitlistCount = session.Bookings.Count(booking => booking.Status == BookingStatus.Waitlisted),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return ClassSessionErrors.NotFound;
        }

        return new ClassSessionResponse(
            row.Id.Value,
            row.GymId.Value,
            row.Title,
            row.InstructorName,
            row.StartUtc,
            row.EndUtc,
            row.Capacity.Value,
            row.SeatsTaken,
            row.Capacity.Value - row.SeatsTaken,
            row.WaitlistCount,
            row.Status,
            row.CancellationReason);
    }
}