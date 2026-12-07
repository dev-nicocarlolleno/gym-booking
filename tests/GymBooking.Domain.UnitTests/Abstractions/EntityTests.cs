using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.UnitTests.Abstractions;

public sealed class EntityTests
{
    private readonly record struct SampleId(Guid Value);

    private sealed class SampleEntity(SampleId id) : Entity<SampleId>(id);

    private sealed class OtherEntity(SampleId id) : Entity<SampleId>(id);

    [Fact]
    public void Entities_WithTheSameTypeAndId_AreEqual()
    {
        var id = new SampleId(Guid.NewGuid());

        var first = new SampleEntity(id);
        var second = new SampleEntity(id);

        first.ShouldBe(second);
        (first == second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Entities_WithDifferentIds_AreNotEqual()
    {
        var first = new SampleEntity(new SampleId(Guid.NewGuid()));
        var second = new SampleEntity(new SampleId(Guid.NewGuid()));

        (first != second).ShouldBeTrue();
    }

    [Fact]
    public void Entities_OfDifferentTypes_WithTheSameId_AreNotEqual()
    {
        var id = new SampleId(Guid.NewGuid());

        Entity<SampleId> first = new SampleEntity(id);
        Entity<SampleId> second = new OtherEntity(id);

        first.Equals(second).ShouldBeFalse();
    }
}