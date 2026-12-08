using GymBooking.Domain.Members;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.Members;

public sealed class MembershipTests
{
    private static readonly Membership January = Membership.Create(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero)).Value;

    [Fact]
    public void IsActiveAt_IncludesTheStart()
    {
        January.IsActiveAt(January.ValidFromUtc).ShouldBeTrue();
    }

    [Fact]
    public void IsActiveAt_ExcludesTheEnd()
    {
        January.IsActiveAt(January.ValidUntilUtc).ShouldBeFalse();
    }

    [Fact]
    public void IsActiveAt_BeforeTheStart_IsFalse()
    {
        January.IsActiveAt(January.ValidFromUtc.AddTicks(-1)).ShouldBeFalse();
    }

    [Fact]
    public void Create_EndingBeforeOrAtStart_Fails()
    {
        Membership.Create(Now, Now).Error.ShouldBe(MemberErrors.InvalidMembershipPeriod);
    }

    [Fact]
    public void RenewUntil_KeepsTheStartAndReturnsANewMembership()
    {
        var renewed = January.RenewUntil(January.ValidUntilUtc.AddMonths(1), now: January.ValidFromUtc.AddDays(10)).Value;

        renewed.ValidFromUtc.ShouldBe(January.ValidFromUtc);
        renewed.ShouldNotBeSameAs(January);
        January.ValidUntilUtc.ShouldBe(new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void RenewUntil_AfterTheMembershipLapsed_StartsAtTheRenewal_SoTheGapIsNotCovered()
    {
        var june1 = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var renewed = January.RenewUntil(june1.AddMonths(1), now: june1).Value;

        renewed.ValidFromUtc.ShouldBe(june1);
        renewed.IsActiveAt(new DateTimeOffset(2027, 3, 15, 0, 0, 0, TimeSpan.Zero)).ShouldBeFalse();
    }

    [Fact]
    public void RenewUntil_EndingBeforeNow_Fails()
    {
        var june1 = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);

        January.RenewUntil(june1.AddDays(-1), now: june1).Error.ShouldBe(MemberErrors.RenewalMustExtendMembership);
    }
}