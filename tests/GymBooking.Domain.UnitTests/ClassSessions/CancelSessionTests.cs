using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class CancelSessionTests
{
    [Fact]
    public void Cancel_CancelsEverySeatAndWaitlistPlace_AndNamesTheAffectedMembers()
    {
        var session = NewSession(capacity: 1);
        var confirmedMember = NewMember();
        var waitlistedMember = NewMember();
        var confirmed = session.Book(confirmedMember, Policy, Now).Value;
        var waitlisted = session.Book(waitlistedMember, Policy, Now).Value;

        session.Cancel("  Instructor is ill  ", Now.AddHours(23)).IsSuccess.ShouldBeTrue();

        session.Status.ShouldBe(ClassSessionStatus.Cancelled);
        session.CancellationReason.ShouldBe("Instructor is ill");
        session.BookingOf(confirmed).Status.ShouldBe(BookingStatus.Cancelled);
        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Cancelled);

        var cancelled = session.DomainEvents.OfType<ClassSessionCancelled>().ShouldHaveSingleItem();
        cancelled.AffectedMemberIds.ShouldBe([confirmedMember.Id, waitlistedMember.Id], ignoreOrder: true);
    }

    [Fact]
    public void Cancel_DoesNotTouchBookingsThatWereAlreadyCancelled()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), Policy, Now).Value;
        session.CancelBooking(bookingId, Policy, Now);

        session.Cancel("Room flooded", Now);

        session.DomainEvents.OfType<ClassSessionCancelled>().ShouldHaveSingleItem().AffectedMemberIds.ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_WithoutReason_Fails()
    {
        NewSession().Cancel(" ", Now).Error.ShouldBe(ClassSessionErrors.CancellationReasonRequired);
    }

    [Fact]
    public void Cancel_AfterTheEnd_Fails()
    {
        NewSession().Cancel("Too late", Now.AddDays(1).AddHours(1)).Error.ShouldBe(ClassSessionErrors.AlreadyEnded);
    }

    [Fact]
    public void Cancel_Twice_Fails()
    {
        var session = NewSession();
        session.Cancel("Instructor is ill", Now);

        session.Cancel("Instructor is ill", Now).Error.ShouldBe(ClassSessionErrors.NotScheduled);
    }
}