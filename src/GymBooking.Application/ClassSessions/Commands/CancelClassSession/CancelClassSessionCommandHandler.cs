using GymBooking.Application.Abstractions.Authorization;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.CancelClassSession;

internal sealed class CancelClassSessionCommandHandler(
    IClassSessionRepository classSessions,
    TimeProvider timeProvider) : ICommandHandler<CancelClassSessionCommand>
{
    public async Task<Result> HandleAsync(CancelClassSessionCommand command, CancellationToken cancellationToken)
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

        return session.Cancel(command.Reason, timeProvider.GetUtcNow());
    }
}