using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using GymBooking.Domain.Members;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class CancelBookingTests
{
    // Default session starts at Now + 1 day; the late-cancellation cutoff is 2 hours before that.
    private static readonly DateTimeOffset BeforeCutoff = Now.AddHours(20);
    private static readonly DateTimeOffset AfterCutoff = Now.AddHours(23);

    [Fact]
    public void Cancel_ConfirmedBookingBeforeCutoff_IsCancelledAndNotLate()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), TestGym, Now).Value;

        session.CancelBooking(bookingId, TestGym, NoMembers, BeforeCutoff).IsSuccess.ShouldBeTrue();

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.Cancelled);
        session.DomainEvents.OfType<BookingCancelled>().ShouldHaveSingleItem().IsLate.ShouldBeFalse();
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_ConfirmedBookingAfterCutoff_IsALateCancellation()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), TestGym, Now).Value;

        session.CancelBooking(bookingId, TestGym, NoMembers, AfterCutoff);

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.LateCancelled);
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldHaveSingleItem();
    }

    [Fact]
    public void Cancel_WaitlistPlaceAfterCutoff_IsNeverLate()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), TestGym, Now);
        var waitlisted = session.Book(NewMember(), TestGym, Now).Value;

        session.CancelBooking(waitlisted, TestGym, NoMembers, AfterCutoff);

        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Cancelled);
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_ConfirmedBooking_PromotesTheFirstWaitlistedMemberImmediately()
    {
        var session = NewSession(capacity: 1);
        var (first, second) = (NewMember(), NewMember());
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var firstInLine = session.Book(first, TestGym, Now).Value;
        var secondInLine = session.Book(second, TestGym, Now).Value;

        session.CancelBooking(confirmed, TestGym, [first, second], BeforeCutoff);

        session.BookingOf(firstInLine).Status.ShouldBe(BookingStatus.Confirmed);
        session.BookingOf(secondInLine).Status.ShouldBe(BookingStatus.Waitlisted);
        session.SeatsTaken.ShouldBe(1);
        var promoted = session.DomainEvents.OfType<WaitlistedMemberPromoted>().ShouldHaveSingleItem();
        promoted.BookingId.ShouldBe(firstInLine);
        promoted.OnShortNotice.ShouldBeFalse();
    }

    [Fact]
    public void Cancel_ConfirmedBooking_SkipsWaitlistedMembersWhoCanNoLongerBook()
    {
        var session = NewSession(capacity: 1);
        var (suspended, eligible) = (NewMember(), NewMember());
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var skipped = session.Book(suspended, TestGym, Now).Value;
        var promoted = session.Book(eligible, TestGym, Now).Value;
        suspended.Suspend(Now);

        session.CancelBooking(confirmed, TestGym, [suspended, eligible], BeforeCutoff);

        session.BookingOf(skipped).Status.ShouldBe(BookingStatus.Waitlisted);
        session.BookingOf(promoted).Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public void Cancel_ConfirmedBooking_TreatsWaitlistedMembersNotPassedInAsUnableToBook()
    {
        var session = NewSession(capacity: 1);
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var waitlisted = session.Book(NewMember(), TestGym, Now).Value;

        session.CancelBooking(confirmed, TestGym, NoMembers, BeforeCutoff);

        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Waitlisted);
        session.AvailableSeats.ShouldBe(1);
    }

    [Fact]
    public void Cancel_LateConfirmedBooking_PromotesOnShortNotice()
    {
        var session = NewSession(capacity: 1);
        var member = NewMember();
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var waitlisted = session.Book(member, TestGym, Now).Value;

        session.CancelBooking(confirmed, TestGym, [member], AfterCutoff);

        var booking = session.BookingOf(waitlisted);
        booking.Status.ShouldBe(BookingStatus.Confirmed);
        booking.PromotedOnShortNotice.ShouldBeTrue();
        session.DomainEvents.OfType<WaitlistedMemberPromoted>().ShouldHaveSingleItem().OnShortNotice.ShouldBeTrue();
    }

    [Fact]
    public void Cancel_WaitlistPlace_DoesNotPromoteAnyone()
    {
        var session = NewSession(capacity: 1);
        var (first, second) = (NewMember(), NewMember());
        session.Book(NewMember(), TestGym, Now);
        var firstPlace = session.Book(first, TestGym, Now).Value;
        var secondPlace = session.Book(second, TestGym, Now).Value;

        session.CancelBooking(firstPlace, TestGym, [first, second], BeforeCutoff);

        session.BookingOf(secondPlace).Status.ShouldBe(BookingStatus.Waitlisted);
        session.DomainEvents.OfType<WaitlistedMemberPromoted>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_AlreadyCancelledBooking_IsAnInvalidTransition()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), TestGym, Now).Value;
        session.CancelBooking(bookingId, TestGym, NoMembers, BeforeCutoff);

        session.CancelBooking(bookingId, TestGym, NoMembers, BeforeCutoff).Error.ShouldBe(ClassSessionErrors.InvalidBookingTransition);
    }

    [Fact]
    public void Cancel_UnknownBooking_IsNotFound()
    {
        var session = NewSession();

        session.CancelBooking(BookingId.New(), TestGym, NoMembers, Now).Error.ShouldBe(ClassSessionErrors.BookingNotFound);
    }

    [Fact]
    public void Cancel_AfterTheSessionStarted_Fails()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), TestGym, Now).Value;

        session.CancelBooking(bookingId, TestGym, NoMembers, Now.AddDays(1)).Error.ShouldBe(ClassSessionErrors.AlreadyStarted);
    }

    [Fact]
    public void Rebooking_AfterCancelling_GoesToTheBackOfTheLine()
    {
        var session = NewSession(capacity: 1);
        var (leaver, stayer) = (NewMember(), NewMember());
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var leaverFirstPlace = session.Book(leaver, TestGym, Now).Value;
        var stayerPlace = session.Book(stayer, TestGym, Now).Value;
        session.CancelBooking(leaverFirstPlace, TestGym, NoMembers, Now);
        session.Book(leaver, TestGym, Now);

        session.CancelBooking(confirmed, TestGym, [leaver, stayer], BeforeCutoff);

        session.BookingOf(stayerPlace).Status.ShouldBe(BookingStatus.Confirmed);
    }
}