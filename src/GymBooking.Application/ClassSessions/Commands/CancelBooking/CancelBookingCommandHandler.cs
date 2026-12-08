using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Application.ClassSessions.Commands.CancelBooking;

internal sealed class CancelBookingCommandHandler(
    IClassSessionRepository classSessions,
    IMemberRepository members,
    IGymRepository gyms,
    TimeProvider timeProvider) : ICommandHandler<CancelBookingCommand>
{
    public async Task<Result> HandleAsync(CancelBookingCommand command, CancellationToken cancellationToken)
    {
        var session = await classSessions.GetByIdAsync(command.ClassSessionId, cancellationToken);
        if (session is null)
        {
            return ClassSessionErrors.NotFound;
        }

        // Someone else's booking is reported as not found, so ids cannot be probed.
        var booking = session.Bookings.FirstOrDefault(candidate => candidate.Id == command.BookingId);
        if (booking is null || booking.MemberId != command.MemberId)
        {
            return ClassSessionErrors.BookingNotFound;
        }

        var gym = await gyms.GetByIdAsync(session.GymId, cancellationToken);
        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        var now = timeProvider.GetUtcNow();

        // A seat can only be handed on when a confirmed booking is cancelled in time. Only then are
        // the waitlisted members loaded, so the session can check they may still book.
        var mayPromote = booking.Status == BookingStatus.Confirmed
            && session.Status == ClassSessionStatus.Scheduled
            && now < session.TimeSlot.StartUtc;

        IReadOnlyList<Member> waitlistedMembers = [];
        if (mayPromote)
        {
            var waitlistedIds = session.Bookings
                .Where(candidate => candidate.Status == BookingStatus.Waitlisted)
                .Select(candidate => candidate.MemberId)
                .ToList();
            waitlistedMembers = await members.GetByIdsAsync(waitlistedIds, cancellationToken);
        }

        return session.CancelBooking(command.BookingId, gym, waitlistedMembers, now);
    }
}