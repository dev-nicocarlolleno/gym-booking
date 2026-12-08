using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Gyms.Queries.GetTimetable;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Queries;

internal sealed class GetTimetableQueryHandler(GymBookingDbContext db) : IQueryHandler<GetTimetableQuery, TimetableResponse>
{
    public async Task<Result<TimetableResponse>> HandleAsync(GetTimetableQuery query, CancellationToken cancellationToken)
    {
        // The default SQL Server collation is case-insensitive, so "Downtown-Fitness" finds the gym too.
        var gym = await db.Gyms.AsNoTracking()
            .Where(candidate => candidate.Slug == query.GymSlug)
            .Select(candidate => new { candidate.Id, candidate.Name, candidate.Slug, candidate.TimeZoneId })
            .SingleOrDefaultAsync(cancellationToken);

        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        // Cancelled classes stay listed with their status, so members see what changed.
        var rows = await db.ClassSessions.AsNoTracking()
            .Where(session => session.GymId == gym.Id
                && session.TimeSlot.StartUtc >= query.FromUtc
                && session.TimeSlot.StartUtc < query.ToUtc
                && session.Status != ClassSessionStatus.Completed)
            .OrderBy(session => session.TimeSlot.StartUtc)
            .Select(session => new
            {
                session.Id,
                session.Title,
                session.InstructorName,
                session.TimeSlot.StartUtc,
                session.TimeSlot.EndUtc,
                session.Capacity,
                session.Status,
                SeatsTaken = session.Bookings.Count(booking => booking.Status == BookingStatus.Confirmed || booking.Status == BookingStatus.CheckedIn),
                WaitlistCount = session.Bookings.Count(booking => booking.Status == BookingStatus.Waitlisted),
            })
            .ToListAsync(cancellationToken);

        var sessions = rows
            .Select(row => new TimetableEntry(
                row.Id.Value,
                row.Title,
                row.InstructorName,
                row.StartUtc,
                row.EndUtc,
                row.Capacity.Value,
                row.Capacity.Value - row.SeatsTaken,
                row.WaitlistCount,
                row.Status))
            .ToList();

        return new TimetableResponse(gym.Name, gym.Slug, gym.TimeZoneId, sessions);
    }
}