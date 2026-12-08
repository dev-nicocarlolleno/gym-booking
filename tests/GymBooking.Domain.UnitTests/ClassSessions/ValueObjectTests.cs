using GymBooking.Domain.ClassSessions;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(Capacity.Min)]
    [InlineData(Capacity.Max)]
    public void Capacity_InRange_IsCreated(int value)
    {
        Capacity.Create(value).Value.Value.ShouldBe(value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Capacity.Max + 1)]
    public void Capacity_OutOfRange_Fails(int value)
    {
        Capacity.Create(value).Error.ShouldBe(ClassSessionErrors.InvalidCapacity);
    }

    [Fact]
    public void Capacities_WithTheSameValue_AreEqual()
    {
        Capacity.Create(12).Value.ShouldBe(Capacity.Create(12).Value);
    }

    [Fact]
    public void TimeSlot_EndingAfterStart_IsCreatedInUtc()
    {
        var manilaStart = new DateTimeOffset(2026, 12, 9, 7, 0, 0, TimeSpan.FromHours(8));

        var slot = TimeSlot.Create(manilaStart, manilaStart.AddMinutes(45)).Value;

        slot.StartUtc.Offset.ShouldBe(TimeSpan.Zero);
        slot.StartUtc.ShouldBe(manilaStart);
        slot.Duration.ShouldBe(TimeSpan.FromMinutes(45));
    }

    [Fact]
    public void TimeSlot_WithZeroLength_Fails()
    {
        TimeSlot.Create(Now, Now).Error.ShouldBe(ClassSessionErrors.InvalidTimeSlot);
    }

    [Fact]
    public void TimeSlot_EndingBeforeStart_Fails()
    {
        TimeSlot.Create(Now, Now.AddMinutes(-1)).Error.ShouldBe(ClassSessionErrors.InvalidTimeSlot);
    }
}