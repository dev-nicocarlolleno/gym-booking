using GymBooking.Application.Abstractions.Authorization;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.ClassSessions.Commands.CheckInMember;

internal sealed class CheckInMemberCommandHandler(
    IClassSessionRepository classSessions,
    IGymRepository gyms,
    TimeProvider timeProvider) : ICommandHandler<CheckInMemberCommand>
{
    public async Task<Result> HandleAsync(CheckInMemberCommand command, CancellationToken cancellationToken)
    {
        var session = await classSessions.GetByIdAsync(command.ClassSessionId, cancellationToken);
        if (session is null)
        {
            return ClassSessionErrors.NotFound;
        }

        if (session.GymId != command.StaffGymId)
        {
            return AccessErrors.OtherGym;
        }

        var gym = await gyms.GetByIdAsync(session.GymId, cancellationToken);
        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        return session.CheckIn(command.BookingId, gym, timeProvider.GetUtcNow());
    }
}