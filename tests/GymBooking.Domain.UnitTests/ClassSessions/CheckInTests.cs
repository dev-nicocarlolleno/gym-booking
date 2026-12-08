using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class CheckInTests
{
    // Default session starts at Now + 1 day; check-in runs from 30 minutes before to 15 minutes after.
    private static readonly DateTimeOffset Start = Now.AddDays(1);

    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(15)]
    public void CheckIn_InsideTheWindow_ChecksTheMemberIn(int minutesFromStart)
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CheckIn(bookingId, Policy, Start.AddMinutes(minutesFromStart)).IsSuccess.ShouldBeTrue();

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.CheckedIn);
        session.DomainEvents.OfType<MemberCheckedIn>().ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(-31)]
    [InlineData(16)]
    public void CheckIn_OutsideTheWindow_Fails(int minutesFromStart)
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CheckIn(bookingId, Policy, Start.AddMinutes(minutesFromStart)).Error.ShouldBe(ClassSessionErrors.CheckInWindowClosed);
    }

    [Fact]
    public void CheckIn_WaitlistedMember_IsAnInvalidTransition()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), Policy, Now);
        var waitlisted = session.Book(NewMember(), Policy, Now).Value;

        session.CheckIn(waitlisted, Policy, Start).Error.ShouldBe(ClassSessionErrors.InvalidBookingTransition);
    }

    [Fact]
    public void CheckIn_Twice_IsAnInvalidTransition()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;
        session.CheckIn(bookingId, Policy, Start);

        session.CheckIn(bookingId, Policy, Start).Error.ShouldBe(ClassSessionErrors.InvalidBookingTransition);
    }

    [Fact]
    public void CheckedInMember_StillHoldsTheirSeat()
    {
        var session = NewSession(capacity: 1);
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CheckIn(bookingId, Policy, Start);

        session.AvailableSeats.ShouldBe(0);
    }

    [Fact]
    public void CheckIn_UnknownBooking_IsNotFound()
    {
        NewSession().CheckIn(BookingId.New(), Policy, Start).Error.ShouldBe(ClassSessionErrors.BookingNotFound);
    }
}