using GymBooking.Domain.ClassSessions;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class BookingStateMachineTests
{
    public static TheoryData<BookingStatus, BookingStatus> AllowedTransitions => new()
    {
        { BookingStatus.Waitlisted, BookingStatus.Confirmed },
        { BookingStatus.Waitlisted, BookingStatus.Cancelled },
        { BookingStatus.Waitlisted, BookingStatus.Expired },
        { BookingStatus.Confirmed, BookingStatus.CheckedIn },
        { BookingStatus.Confirmed, BookingStatus.Cancelled },
        { BookingStatus.Confirmed, BookingStatus.LateCancelled },
        { BookingStatus.Confirmed, BookingStatus.NoShow },
    };

    [Theory]
    [MemberData(nameof(AllowedTransitions))]
    public void Transition_InTheStateMachine_IsAllowed(BookingStatus from, BookingStatus to)
    {
        Booking.CanTransition(from, to).ShouldBeTrue();
    }

    [Fact]
    public void EveryOtherTransition_IsRejected()
    {
        var allowed = AllowedTransitions.Select(row => (row.Data.Item1, row.Data.Item2)).ToHashSet();

        foreach (var from in Enum.GetValues<BookingStatus>())
        {
            foreach (var to in Enum.GetValues<BookingStatus>())
            {
                Booking.CanTransition(from, to).ShouldBe(allowed.Contains((from, to)), $"{from} -> {to}");
            }
        }
    }

    [Theory]
    [InlineData(BookingStatus.CheckedIn)]
    [InlineData(BookingStatus.NoShow)]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.LateCancelled)]
    [InlineData(BookingStatus.Expired)]
    public void FinalStates_HaveNoWayOut(BookingStatus final)
    {
        Enum.GetValues<BookingStatus>().ShouldAllBe(to => !Booking.CanTransition(final, to));
    }
}