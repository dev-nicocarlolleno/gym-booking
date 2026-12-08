using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class BookTests
{
    [Fact]
    public void Book_WhenSeatIsFree_ConfirmsTheBooking()
    {
        var session = NewSession(capacity: 2);
        var member = NewMember();

        var bookingId = session.Book(member, TestGym, Now).Value;

        var booking = session.BookingOf(bookingId);
        booking.Status.ShouldBe(BookingStatus.Confirmed);
        booking.MemberId.ShouldBe(member.Id);
        session.AvailableSeats.ShouldBe(1);
        session.DomainEvents.OfType<BookingConfirmed>().ShouldHaveSingleItem().MemberId.ShouldBe(member.Id);
    }

    [Fact]
    public void Book_WhenSessionIsFull_JoinsWaitlist()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), TestGym, Now);

        var bookingId = session.Book(NewMember(), TestGym, Now).Value;

        session.BookingOf(bookingId).Status.ShouldBe(BookingStatus.Waitlisted);
        session.WaitlistCount.ShouldBe(1);
        session.DomainEvents.OfType<MemberWaitlisted>().ShouldHaveSingleItem().Position.ShouldBe(1);
    }

    [Fact]
    public void Book_WhenSessionAndWaitlistAreFull_FailsWithFull()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), TestGym, Now);
        session.Book(NewMember(), TestGym, Now);
        session.Book(NewMember(), TestGym, Now);

        session.Book(NewMember(), TestGym, Now).Error.ShouldBe(ClassSessionErrors.Full);
        session.SeatsTaken.ShouldBe(1);
        session.WaitlistCount.ShouldBe(Policy.MaxWaitlistSize);
    }

    [Fact]
    public void Book_WhenWaitlistIsTurnedOff_FailsWithFullOnceSeatsAreGone()
    {
        var gym = NewGym(BookingPolicy.Create(TimeSpan.FromDays(7), TimeSpan.FromHours(2), TimeSpan.Zero, TimeSpan.Zero, 0).Value);
        var session = NewSession(capacity: 1, gymId: gym.Id);
        session.Book(NewMember(gymId: gym.Id), gym, Now);

        session.Book(NewMember(gymId: gym.Id), gym, Now).Error.ShouldBe(ClassSessionErrors.Full);
    }

    [Fact]
    public void Book_NeverConfirmsMoreBookingsThanCapacity()
    {
        var session = NewSession(capacity: 3);

        for (var i = 0; i < 10; i++)
        {
            session.Book(NewMember(), TestGym, Now);
        }

        session.Bookings.Count(booking => booking.Status == BookingStatus.Confirmed).ShouldBe(3);
    }

    [Fact]
    public void Book_WhenMemberAlreadyHasAnActiveBooking_Fails()
    {
        var session = NewSession();
        var member = NewMember();
        session.Book(member, TestGym, Now);

        session.Book(member, TestGym, Now).Error.ShouldBe(ClassSessionErrors.AlreadyBooked);
    }

    [Fact]
    public void Book_WhenMemberIsAlreadyWaitlisted_Fails()
    {
        var session = NewSession(capacity: 1);
        session.Book(NewMember(), TestGym, Now);
        var member = NewMember();
        session.Book(member, TestGym, Now);

        session.Book(member, TestGym, Now).Error.ShouldBe(ClassSessionErrors.AlreadyBooked);
    }

    [Fact]
    public void Book_AfterCancellingAnEarlierBooking_Succeeds()
    {
        var session = NewSession();
        var member = NewMember();
        var first = session.Book(member, TestGym, Now).Value;
        session.CancelBooking(first, TestGym, NoMembers, Now);

        session.Book(member, TestGym, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Book_ByMemberOfAnotherGym_IsForbidden()
    {
        var session = NewSession();

        session.Book(NewMember(gymId: GymId.New()), TestGym, Now).Error.ShouldBe(ClassSessionErrors.MemberFromAnotherGym);
    }

    [Fact]
    public void Book_WhenMembershipEndsBeforeTheSession_Fails()
    {
        var session = NewSession(start: Now.AddDays(5));
        var expiresTomorrow = Membership.Create(Now.AddDays(-30), Now.AddDays(1)).Value;

        session.Book(NewMember(membership: expiresTomorrow), TestGym, Now).Error.ShouldBe(MemberErrors.CannotBook);
    }

    [Fact]
    public void Book_WhenMemberIsSuspended_Fails()
    {
        var session = NewSession();
        var member = NewMember();
        member.Suspend(Now);

        session.Book(member, TestGym, Now).Error.ShouldBe(MemberErrors.CannotBook);
    }

    [Fact]
    public void Book_BeforeTheBookingWindowOpens_Fails()
    {
        var session = NewSession(start: Now.AddDays(8));

        session.Book(NewMember(), TestGym, Now).Error.ShouldBe(ClassSessionErrors.BookingNotOpenYet);
    }

    [Fact]
    public void Book_ExactlyWhenTheBookingWindowOpens_Succeeds()
    {
        var session = NewSession(start: Now.AddDays(7));

        session.Book(NewMember(), TestGym, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Book_AfterTheSessionStarted_Fails()
    {
        var session = NewSession(start: Now.AddHours(1));

        session.Book(NewMember(), TestGym, Now.AddHours(1)).Error.ShouldBe(ClassSessionErrors.AlreadyStarted);
    }

    [Fact]
    public void Book_WhenSessionIsCancelled_Fails()
    {
        var session = NewSession();
        session.Cancel("Instructor is ill", Now);

        session.Book(NewMember(), TestGym, Now).Error.ShouldBe(ClassSessionErrors.NotScheduled);
    }

    [Fact]
    public void Book_TouchesTheSession_SoConcurrencyChecksCoverIt()
    {
        var session = NewSession();
        var later = Now.AddMinutes(5);

        session.Book(NewMember(), TestGym, later);

        session.UpdatedAtUtc.ShouldBe(later);
    }

    [Fact]
    public void Book_WithAnotherGymsRules_IsABugAndThrows()
    {
        var session = NewSession();
        var otherGym = NewGym(BookingPolicy.Default);

        Should.Throw<ArgumentException>(() => session.Book(NewMember(), otherGym, Now));
    }

    [Fact]
    public void Book_NumbersBookingsInOrder_SoTheWaitlistIsServedFirstComeFirstServed()
    {
        var session = NewSession(capacity: 1);

        var first = session.Book(NewMember(), TestGym, Now).Value;
        var second = session.Book(NewMember(), TestGym, Now).Value;

        session.BookingOf(second).Sequence.ShouldBeGreaterThan(session.BookingOf(first).Sequence);
    }
}