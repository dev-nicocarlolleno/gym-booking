using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;

internal sealed class ScheduleClassSessionCommandHandler(
    IGymRepository gyms,
    IClassSessionRepository classSessions,
    TimeProvider timeProvider) : ICommandHandler<ScheduleClassSessionCommand, ClassSessionId>
{
    public async Task<Result<ClassSessionId>> HandleAsync(ScheduleClassSessionCommand command, CancellationToken cancellationToken)
    {
        var gym = await gyms.GetByIdAsync(command.GymId, cancellationToken);
        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        var timeSlot = TimeSlot.Create(command.StartsAtUtc, command.EndsAtUtc);
        if (timeSlot.IsFailure)
        {
            return timeSlot.Error;
        }

        var capacity = Capacity.Create(command.Capacity);
        if (capacity.IsFailure)
        {
            return capacity.Error;
        }

        var scheduled = ClassSession.Schedule(
            gym.Id, command.Title, command.InstructorName, timeSlot.Value, capacity.Value, timeProvider.GetUtcNow());
        if (scheduled.IsFailure)
        {
            return scheduled.Error;
        }

        classSessions.Add(scheduled.Value);
        return scheduled.Value.Id;
    }
}