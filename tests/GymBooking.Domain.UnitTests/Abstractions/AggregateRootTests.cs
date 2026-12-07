using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.UnitTests.Abstractions;

public sealed class AggregateRootTests
{
    private readonly record struct SampleId(Guid Value);

    private sealed record SomethingHappened(DateTimeOffset OccurredAtUtc) : DomainEvent(OccurredAtUtc);

    private sealed class SampleAggregate(SampleId id) : AggregateRoot<SampleId>(id)
    {
        public void DoSomething(DateTimeOffset now) => Raise(new SomethingHappened(now));
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Behavior_RaisesADomainEvent()
    {
        var aggregate = new SampleAggregate(new SampleId(Guid.NewGuid()));

        aggregate.DoSomething(Now);

        var raised = aggregate.DomainEvents.ShouldHaveSingleItem();
        raised.ShouldBeOfType<SomethingHappened>().OccurredAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void ClearDomainEvents_RemovesRaisedEvents()
    {
        var aggregate = new SampleAggregate(new SampleId(Guid.NewGuid()));
        aggregate.DoSomething(Now);

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void DomainEvents_GetUniqueIds()
    {
        var first = new SomethingHappened(Now);
        var second = new SomethingHappened(Now);

        first.EventId.ShouldNotBe(second.EventId);
    }
}