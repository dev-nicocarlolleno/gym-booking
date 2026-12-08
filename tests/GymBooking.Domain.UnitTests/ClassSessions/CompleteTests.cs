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
        var attended = session.Book(NewMember(), Policy, Now).Value;
        var noShow = session.Book(NewMember(), Policy, Now).Value;
        var waitlisted = session.Book(NewMember(), Policy, Now).Value;
        session.CheckIn(attended, Policy, Start);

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
        var bookingId = session.Book(NewMember(), Policy, Now).Value;
        session.Complete(End);

        session.CheckIn(bookingId, Policy, End).Error.ShouldBe(ClassSessionErrors.NotScheduled);
    }
}