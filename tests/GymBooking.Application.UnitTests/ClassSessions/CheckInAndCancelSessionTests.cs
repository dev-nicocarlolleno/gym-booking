using GymBooking.Application.Abstractions.Authorization;
using GymBooking.Application.ClassSessions.Commands.CancelClassSession;
using GymBooking.Application.ClassSessions.Commands.CheckInMember;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.UnitTests.ClassSessions;

public sealed class CheckInAndCancelSessionTests
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task CheckIn_InsideTheWindow_ChecksTheMemberIn()
    {
        var session = _world.AddSession();
        var bookingId = session.Book(_world.AddMember(), _world.Gym, TestWorld.Now).Value;
        _world.Clock.SetUtcNow(session.TimeSlot.StartUtc);
        var handler = new CheckInMemberCommandHandler(_world.ClassSessions, _world.Gyms, _world.Clock);

        var result = await handler.HandleAsync(new(session.Id, bookingId, _world.Gym.Id), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        session.Bookings.Single().Status.ShouldBe(BookingStatus.CheckedIn);
    }

    [Fact]
    public async Task CheckIn_TooEarly_ReturnsTheDomainError()
    {
        var session = _world.AddSession();
        var bookingId = session.Book(_world.AddMember(), _world.Gym, TestWorld.Now).Value;
        var handler = new CheckInMemberCommandHandler(_world.ClassSessions, _world.Gyms, _world.Clock);

        var result = await handler.HandleAsync(new(session.Id, bookingId, _world.Gym.Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.CheckInWindowClosed);
    }

    [Fact]
    public async Task CheckIn_ByStaffOfAnotherGym_IsForbidden()
    {
        var session = _world.AddSession();
        var bookingId = session.Book(_world.AddMember(), _world.Gym, TestWorld.Now).Value;
        _world.Clock.SetUtcNow(session.TimeSlot.StartUtc);
        var handler = new CheckInMemberCommandHandler(_world.ClassSessions, _world.Gyms, _world.Clock);

        var result = await handler.HandleAsync(new(session.Id, bookingId, GymId.New()), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(AccessErrors.OtherGym);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task CancelSession_BeforeItStarts_CancelsIt()
    {
        var session = _world.AddSession();
        var handler = new CancelClassSessionCommandHandler(_world.ClassSessions, _world.Clock);

        var result = await handler.HandleAsync(new(session.Id, "Instructor is ill", _world.Gym.Id), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        session.Status.ShouldBe(ClassSessionStatus.Cancelled);
    }

    [Fact]
    public async Task CancelSession_ByStaffOfAnotherGym_IsForbidden()
    {
        var session = _world.AddSession();
        var handler = new CancelClassSessionCommandHandler(_world.ClassSessions, _world.Clock);

        var result = await handler.HandleAsync(new(session.Id, "Instructor is ill", GymId.New()), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(AccessErrors.OtherGym);
        session.Status.ShouldBe(ClassSessionStatus.Scheduled);
    }

    [Fact]
    public async Task CancelSession_Unknown_IsNotFound()
    {
        var handler = new CancelClassSessionCommandHandler(_world.ClassSessions, _world.Clock);

        var result = await handler.HandleAsync(new(ClassSessionId.New(), "Instructor is ill", _world.Gym.Id), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.NotFound);
    }
}