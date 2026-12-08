using GymBooking.Application.ClassSessions.Commands.CancelClassSession;
using GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.UnitTests.Behaviors;

public sealed class ValidatorTests
{
    private static ScheduleClassSessionCommand Schedule(string title) =>
        new(GymId.New(), title, "Jo Tan", TestWorld.Now.AddDays(1), TestWorld.Now.AddDays(1).AddHours(1), 10);

    [Fact]
    public void Title_IsMeasuredAfterTrimming_LikeTheDomainDoes()
    {
        var paddedButValid = $" {new string('a', ClassSession.MaxTitleLength)} ";

        new ScheduleClassSessionCommandValidator().Validate(Schedule(paddedButValid)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Title_LongerThanTheLimitAfterTrimming_IsInvalid()
    {
        var tooLong = new string('a', ClassSession.MaxTitleLength + 1);

        new ScheduleClassSessionCommandValidator().Validate(Schedule(tooLong))
            .Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Title");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_Blank_IsInvalid(string title)
    {
        new ScheduleClassSessionCommandValidator().Validate(Schedule(title)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void CancellationReason_IsMeasuredAfterTrimming()
    {
        var paddedButValid = $"  {new string('r', ClassSession.MaxCancellationReasonLength)}  ";

        new CancelClassSessionCommandValidator().Validate(new CancelClassSessionCommand(ClassSessionId.New(), paddedButValid, GymId.New()))
            .IsValid.ShouldBeTrue();
    }
}