using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Application.ClassSessions.Commands.BookClassSession;

internal sealed class BookClassSessionCommandHandler(
    IClassSessionRepository classSessions,
    IMemberRepository members,
    IGymRepository gyms,
    TimeProvider timeProvider) : ICommandHandler<BookClassSessionCommand, BookingId>
{
    public async Task<Result<BookingId>> HandleAsync(BookClassSessionCommand command, CancellationToken cancellationToken)
    {
        var session = await classSessions.GetByIdAsync(command.ClassSessionId, cancellationToken);
        if (session is null)
        {
            return ClassSessionErrors.NotFound;
        }

        var member = await members.GetByIdAsync(command.MemberId, cancellationToken);
        if (member is null)
        {
            return MemberErrors.NotFound;
        }

        var gym = await gyms.GetByIdAsync(session.GymId, cancellationToken);
        if (gym is null)
        {
            return GymErrors.NotFound;
        }

        return session.Book(member, gym, timeProvider.GetUtcNow());
    }
}