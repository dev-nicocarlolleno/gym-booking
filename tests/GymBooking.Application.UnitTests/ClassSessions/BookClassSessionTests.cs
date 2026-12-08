using GymBooking.Application.ClassSessions.Commands.BookClassSession;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Members;

namespace GymBooking.Application.UnitTests.ClassSessions;

public sealed class BookClassSessionTests
{
    private readonly TestWorld _world = new();

    private BookClassSessionCommandHandler Handler => new(_world.ClassSessions, _world.Members, _world.Gyms, _world.Clock);

    [Fact]
    public async Task Handle_FreeSeat_ConfirmsTheBooking()
    {
        var session = _world.AddSession();
        var member = _world.AddMember();

        var result = await Handler.HandleAsync(new(session.Id, member.Id), TestContext.Current.CancellationToken);

        session.Bookings.ShouldHaveSingleItem().Id.ShouldBe(result.Value);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task Handle_FullSession_JoinsTheWaitlist()
    {
        var session = _world.AddSession(capacity: 1);
        await Handler.HandleAsync(new(session.Id, _world.AddMember().Id), TestContext.Current.CancellationToken);

        var result = await Handler.HandleAsync(new(session.Id, _world.AddMember().Id), TestContext.Current.CancellationToken);

        session.Bookings.Single(booking => booking.Id == result.Value).Status.ShouldBe(BookingStatus.Waitlisted);
    }

    [Fact]
    public async Task Handle_UnknownSession_IsNotFound()
    {
        var result = await Handler.HandleAsync(new(ClassSessionId.New(), _world.AddMember().Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.NotFound);
    }

    [Fact]
    public async Task Handle_UnknownMember_IsNotFound()
    {
        var result = await Handler.HandleAsync(new(_world.AddSession().Id, MemberId.New()), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(MemberErrors.NotFound);
    }

    [Fact]
    public async Task Handle_SuspendedMember_ReturnsTheDomainError()
    {
        var session = _world.AddSession();
        var member = _world.AddMember();
        member.Suspend(TestWorld.Now);

        var result = await Handler.HandleAsync(new(session.Id, member.Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(MemberErrors.CannotBook);
    }
}