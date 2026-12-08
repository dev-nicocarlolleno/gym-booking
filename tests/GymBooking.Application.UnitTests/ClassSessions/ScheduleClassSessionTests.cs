using GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.UnitTests.ClassSessions;

public sealed class ScheduleClassSessionTests
{
    private readonly TestWorld _world = new();

    private ScheduleClassSessionCommandHandler Handler => new(_world.Gyms, _world.ClassSessions, _world.Clock);

    private ScheduleClassSessionCommand Command(GymId? gymId = null, DateTimeOffset? start = null) =>
        new(gymId ?? _world.Gym.Id, "Spin", "Jo Tan", start ?? TestWorld.Now.AddDays(2), (start ?? TestWorld.Now.AddDays(2)).AddHours(1), 12);

    [Fact]
    public async Task Handle_ValidCommand_AddsTheSessionAndReturnsItsId()
    {
        var result = await Handler.HandleAsync(Command(), TestContext.Current.CancellationToken);

        var session = _world.ClassSessions.Items.ShouldHaveSingleItem().Value;
        session.Id.ShouldBe(result.Value);
        session.Capacity.Value.ShouldBe(12);
        session.GymId.ShouldBe(_world.Gym.Id);
    }

    [Fact]
    public async Task Handle_UnknownGym_IsNotFound()
    {
        var result = await Handler.HandleAsync(Command(gymId: GymId.New()), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(GymErrors.NotFound);
        _world.ClassSessions.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_StartInThePast_ReturnsTheDomainError()
    {
        var result = await Handler.HandleAsync(Command(start: TestWorld.Now.AddHours(-1)), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.StartMustBeInFuture);
    }

    [Fact]
    public async Task Handle_UsesTheInjectedClock()
    {
        _world.Clock.Advance(TimeSpan.FromDays(3));

        var result = await Handler.HandleAsync(Command(start: TestWorld.Now.AddDays(2)), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(ClassSessionErrors.StartMustBeInFuture);
    }
}