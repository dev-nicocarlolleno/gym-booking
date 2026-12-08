using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class ScheduleTests
{
    private static readonly TimeSlot Tomorrow = TimeSlot.Create(Now.AddDays(1), Now.AddDays(1).AddHours(1)).Value;
    private static readonly Capacity Ten = Capacity.Create(10).Value;

    [Fact]
    public void Schedule_WithValidDetails_CreatesAScheduledSessionWithNoBookings()
    {
        var result = ClassSession.Schedule(TestGymId, "  Spin  ", "Jo Tan", Tomorrow, Ten, Now);

        var session = result.Value;
        session.Status.ShouldBe(ClassSessionStatus.Scheduled);
        session.Title.ShouldBe("Spin");
        session.AvailableSeats.ShouldBe(10);
        session.Bookings.ShouldBeEmpty();
        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<ClassSessionScheduled>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Schedule_WithoutTitle_Fails(string title)
    {
        ClassSession.Schedule(TestGymId, title, "Jo Tan", Tomorrow, Ten, Now)
            .Error.ShouldBe(ClassSessionErrors.TitleRequired);
    }

    [Fact]
    public void Schedule_WithTooLongTitle_Fails()
    {
        ClassSession.Schedule(TestGymId, new string('a', ClassSession.MaxTitleLength + 1), "Jo Tan", Tomorrow, Ten, Now)
            .Error.ShouldBe(ClassSessionErrors.TitleRequired);
    }

    [Fact]
    public void Schedule_WithoutInstructor_Fails()
    {
        ClassSession.Schedule(TestGymId, "Spin", " ", Tomorrow, Ten, Now)
            .Error.ShouldBe(ClassSessionErrors.InstructorRequired);
    }

    [Fact]
    public void Schedule_StartingNowOrEarlier_Fails()
    {
        var startsNow = TimeSlot.Create(Now, Now.AddHours(1)).Value;

        ClassSession.Schedule(TestGymId, "Spin", "Jo Tan", startsNow, Ten, Now)
            .Error.ShouldBe(ClassSessionErrors.StartMustBeInFuture);
    }
}