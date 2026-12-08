using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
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
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(bookingId, Policy, BeforeCutoff).IsSuccess.ShouldBeTrue();

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.Cancelled);
        session.DomainEvents.OfType<BookingCancelled>().ShouldHaveSingleItem().IsLate.ShouldBeFalse();
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_ConfirmedBookingAfterCutoff_IsALateCancellation()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(bookingId, Policy, AfterCutoff);

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.LateCancelled);
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldHaveSingleItem();
    }

    [Fact]
    public void Cancel_WaitlistPlaceAfterCutoff_IsNeverLate()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), Policy, Now);
        var waitlisted = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(waitlisted, Policy, AfterCutoff);

        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Cancelled);
        session.DomainEvents.OfType<LateCancellationRecorded>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_ConfirmedBooking_PromotesTheFirstWaitlistedMemberImmediately()
    {
        var session = NewSession(capacity: 1);
        var confirmed = session.Book(NewMember(), Policy, Now).Value;
        var firstInLine = session.Book(NewMember(), Policy, Now).Value;
        var secondInLine = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(confirmed, Policy, BeforeCutoff);

        session.BookingOf(firstInLine).Status.ShouldBe(BookingStatus.Confirmed);
        session.BookingOf(secondInLine).Status.ShouldBe(BookingStatus.Waitlisted);
        session.SeatsTaken.ShouldBe(1);
        session.DomainEvents.OfType<WaitlistedMemberPromoted>().ShouldHaveSingleItem().BookingId.ShouldBe(firstInLine);
    }

    [Fact]
    public void Cancel_LateConfirmedBooking_StillPromotesTheWaitlist()
    {
        var session = NewSession(capacity: 1);
        var confirmed = session.Book(NewMember(), Policy, Now).Value;
        var waitlisted = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(confirmed, Policy, AfterCutoff);

        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public void Cancel_WaitlistPlace_DoesNotPromoteAnyone()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), Policy, Now);
        var first = session.Book(NewMember(), Policy, Now).Value;
        var second = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(first, Policy, BeforeCutoff);

        session.BookingOf(second).Status.ShouldBe(BookingStatus.Waitlisted);
        session.DomainEvents.OfType<WaitlistedMemberPromoted>().ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_AlreadyCancelledBooking_IsAnInvalidTransition()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;
        session.CancelBooking(bookingId, Policy, BeforeCutoff);

        session.CancelBooking(bookingId, Policy, BeforeCutoff).Error.ShouldBe(ClassSessionErrors.InvalidBookingTransition);
    }

    [Fact]
    public void Cancel_UnknownBooking_IsNotFound()
    {
        var session = NewSession();

        session.CancelBooking(BookingId.New(), Policy, Now).Error.ShouldBe(ClassSessionErrors.BookingNotFound);
    }

    [Fact]
    public void Cancel_AfterTheSessionStarted_Fails()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;

        session.CancelBooking(bookingId, Policy, Now.AddDays(1)).Error.ShouldBe(ClassSessionErrors.AlreadyStarted);
    }
}