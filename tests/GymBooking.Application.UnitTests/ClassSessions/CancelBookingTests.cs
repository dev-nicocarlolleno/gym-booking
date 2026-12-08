using GymBooking.Application.ClassSessions.Commands.CancelBooking;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.UnitTests.ClassSessions;

public sealed class CancelBookingTests
{
    private readonly TestWorld _world = new();

    private CancelBookingCommandHandler Handler => new(_world.ClassSessions, _world.Members, _world.Gyms, _world.Clock);

    [Fact]
    public async Task Handle_OwnBooking_CancelsItAndPromotesTheWaitlist()
    {
        var session = _world.AddSession(capacity: 1);
        var (owner, waiting) = (_world.AddMember(), _world.AddMember());
        var confirmed = session.Book(owner, _world.Gym, TestWorld.Now).Value;
        var waitlisted = session.Book(waiting, _world.Gym, TestWorld.Now).Value;

        var result = await Handler.HandleAsync(new(session.Id, confirmed, owner.Id), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        session.Bookings.Single(booking => booking.Id == confirmed).Status.ShouldBe(BookingStatus.Cancelled);
        session.Bookings.Single(booking => booking.Id == waitlisted).Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task Handle_SomeoneElsesBooking_IsReportedAsNotFound_SoIdsCannotBeProbed()
    {
        var session = _world.AddSession();
        var bookingId = session.Book(_world.AddMember(), _world.Gym, TestWorld.Now).Value;

        var result = await Handler.HandleAsync(new(session.Id, bookingId, _world.AddMember().Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.BookingNotFound);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task Handle_UnknownBooking_IsNotFound()
    {
        var session = _world.AddSession();

        var result = await Handler.HandleAsync(new(session.Id, BookingId.New(), _world.AddMember().Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.BookingNotFound);
    }

    [Fact]
    public async Task Handle_UnknownSession_IsNotFound()
    {
        var result = await Handler.HandleAsync(new(ClassSessionId.New(), BookingId.New(), _world.AddMember().Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.NotFound);
    }

    [Fact]
    public async Task Handle_LeavingTheWaitlist_DoesNotLoadWaitlistedMembers()
    {
        var session = _world.AddSession(capacity: 1);
        session.Book(_world.AddMember(), _world.Gym, TestWorld.Now);
        var leaver = _world.AddMember();
        var waitlisted = session.Book(leaver, _world.Gym, TestWorld.Now).Value;

        await Handler.HandleAsync(new(session.Id, waitlisted, leaver.Id), TestContext.Current.CancellationToken);

        _world.Members.GetByIdsCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_ConfirmedBookingInTime_LoadsWaitlistedMembersOnce()
    {
        var session = _world.AddSession(capacity: 1);
        var owner = _world.AddMember();
        var confirmed = session.Book(owner, _world.Gym, TestWorld.Now).Value;

        await Handler.HandleAsync(new(session.Id, confirmed, owner.Id), TestContext.Current.CancellationToken);

        _world.Members.GetByIdsCalls.ShouldBe(1);
    }
}