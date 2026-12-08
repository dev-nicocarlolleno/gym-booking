using GymBooking.Domain.Gyms;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.Gyms;

public sealed class BookingPolicyTests
{
    private static readonly TimeSpan Week = TimeSpan.FromDays(7);
    private static readonly TimeSpan TwoHours = TimeSpan.FromHours(2);

    [Fact]
    public void Create_WithNoBookingWindow_Fails()
    {
        BookingPolicy.Create(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0)
            .Error.ShouldBe(GymErrors.InvalidBookingWindow);
    }

    [Fact]
    public void Create_WithCutoffAsLongAsTheWindow_Fails()
    {
        BookingPolicy.Create(Week, Week, TimeSpan.Zero, TimeSpan.Zero, 0)
            .Error.ShouldBe(GymErrors.InvalidCancellationCutoff);
    }

    [Fact]
    public void Create_WithNegativeCheckIn_Fails()
    {
        BookingPolicy.Create(Week, TwoHours, TimeSpan.FromMinutes(-1), TimeSpan.Zero, 0)
            .Error.ShouldBe(GymErrors.InvalidCheckInWindow);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(BookingPolicy.MaxWaitlistLimit + 1)]
    public void Create_WithWaitlistOutOfRange_Fails(int size)
    {
        BookingPolicy.Create(Week, TwoHours, TimeSpan.Zero, TimeSpan.Zero, size)
            .Error.ShouldBe(GymErrors.InvalidMaxWaitlistSize);
    }

    [Fact]
    public void IsLateCancellation_ExactlyAtTheCutoff_IsNotLate()
    {
        var start = Now.AddHours(2);

        Policy.IsLateCancellation(start, Now).ShouldBeFalse();
        Policy.IsLateCancellation(start, Now.AddTicks(1)).ShouldBeTrue();
    }
}