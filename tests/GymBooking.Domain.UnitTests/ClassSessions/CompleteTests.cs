using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.ClassSessions.Events;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.ClassSessions;

public sealed class CompleteTests
{
    // Default session runs from Now + 1 day for one hour.
    private static readonly DateTimeOffset Start = Now.AddDays(1);
    private static readonly DateTimeOffset End = Start.AddHours(1);

    [Fact]
    public void Complete_AfterTheEnd_MarksNoShowsAndExpiresTheWaitlist()
    {
        var session = NewSession(capacity: 2);
        var attended = session.Book(NewMember(), TestGym, Now).Value;
        var noShow = session.Book(NewMember(), TestGym, Now).Value;
        var waitlisted = session.Book(NewMember(), TestGym, Now).Value;
        session.CheckIn(attended, TestGym, Start);

        session.Complete(End).IsSuccess.ShouldBeTrue();

        session.Status.ShouldBe(ClassSessionStatus.Completed);
        session.BookingOf(attended).Status.ShouldBe(BookingStatus.CheckedIn);
        session.BookingOf(noShow).Status.ShouldBe(BookingStatus.NoShow);
        session.BookingOf(waitlisted).Status.ShouldBe(BookingStatus.Expired);
        session.DomainEvents.OfType<NoShowRecorded>().ShouldHaveSingleItem().BookingId.ShouldBe(noShow);
        session.DomainEvents.OfType<ClassSessionCompleted>().ShouldHaveSingleItem();
    }

    [Fact]
    public void Complete_BeforeTheEnd_Fails()
    {
        NewSession().Complete(End.AddMinutes(-1)).Error.ShouldBe(ClassSessionErrors.NotEnded);
    }

    [Fact]
    public void Complete_Twice_Fails()
    {
        var session = NewSession();
        session.Complete(End);

        session.Complete(End).Error.ShouldBe(ClassSessionErrors.NotScheduled);
    }

    [Fact]
    public void CompletedSession_RejectsCheckIn()
    {
        var session = NewSession();
        var bookingId = session.Book(NewMember(), TestGym, Now).Value;
        session.Complete(End);

        session.CheckIn(bookingId, TestGym, End).Error.ShouldBe(ClassSessionErrors.NotScheduled);
    }

    [Fact]
    public void Complete_DoesNotRecordANoShow_ForAMemberPromotedOnShortNotice()
    {
        var session = NewSession(capacity: 1);
        var member = NewMember();
        var confirmed = session.Book(NewMember(), TestGym, Now).Value;
        var promoted = session.Book(member, TestGym, Now).Value;
        session.CancelBooking(confirmed, TestGym, [member], Start.AddMinutes(-5));

        session.Complete(End);

        session.BookingOf(promoted).Status.ShouldBe(BookingStatus.NoShow);
        session.DomainEvents.OfType<NoShowRecorded>().ShouldBeEmpty();
    }
}