using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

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

        var booking = session.Bookings.FirstOrDefault(candidate => candidate.Id == command.BookingId);
        if (booking is null)
        {
            return ClassSessionErrors.BookingNotFound;
        }

        if (booking.MemberId != command.MemberId)
        {
            return ClassSessionErrors.NotYourBooking;
        }

        var gym = await gyms.GetByIdAsync(session.GymId, cancellationToken);
        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        // The session checks these members are still allowed to book before promoting one of them.
        var waitlistedIds = session.Bookings
            .Where(candidate => candidate.Status == BookingStatus.Waitlisted)
            .Select(candidate => candidate.MemberId)
            .ToList();
        var waitlistedMembers = await members.GetByIdsAsync(waitlistedIds, cancellationToken);

        return session.CancelBooking(command.BookingId, gym, waitlistedMembers, timeProvider.GetUtcNow());
    }
}