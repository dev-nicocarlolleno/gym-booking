using GymBooking.Domain.Members;
using GymBooking.Domain.Members.Events;
using static GymBooking.Domain.UnitTests.TestData;

namespace GymBooking.Domain.UnitTests.Members;

public sealed class MemberTests
{
    private static readonly Email SamsEmail = Email.Create("sam@example.com").Value;
    private static readonly Membership OneYear = Membership.Create(Now, Now.AddYears(1)).Value;

    [Fact]
    public void Register_WithValidDetails_CreatesAnActiveMember()
    {
        var member = Member.Register(TestGymId, "kc-123", "  Sam Cruz ", SamsEmail, OneYear, Now).Value;

        member.Status.ShouldBe(MemberStatus.Active);
        member.FullName.ShouldBe("Sam Cruz");
        member.GymId.ShouldBe(TestGymId);
        member.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MemberRegistered>();
    }

    [Fact]
    public void Register_WithoutName_Fails()
    {
        Member.Register(TestGymId, "kc-123", " ", SamsEmail, OneYear, Now).Error.ShouldBe(MemberErrors.FullNameRequired);
    }

    [Fact]
    public void Register_WithoutUserAccount_Fails()
    {
        Member.Register(TestGymId, "", "Sam Cruz", SamsEmail, OneYear, Now).Error.ShouldBe(MemberErrors.ExternalUserIdRequired);
    }

    [Fact]
    public void CanBookAt_DuringActiveMembership_IsTrue()
    {
        NewMember().CanBookAt(Now.AddDays(1)).ShouldBeTrue();
    }

    [Fact]
    public void CanBookAt_AfterMembershipEnds_IsFalse()
    {
        NewMember().CanBookAt(Now.AddYears(2)).ShouldBeFalse();
    }

    [Fact]
    public void Suspend_ActiveMember_BlocksBooking()
    {
        var member = NewMember();

        member.Suspend(Now).IsSuccess.ShouldBeTrue();

        member.Status.ShouldBe(MemberStatus.Suspended);
        member.CanBookAt(Now.AddDays(1)).ShouldBeFalse();
        member.DomainEvents.OfType<MemberSuspended>().ShouldHaveSingleItem();
    }

    [Fact]
    public void Suspend_Twice_Fails()
    {
        var member = NewMember();
        member.Suspend(Now);

        member.Suspend(Now).Error.ShouldBe(MemberErrors.AlreadySuspended);
    }

    [Fact]
    public void Reactivate_SuspendedMember_AllowsBookingAgain()
    {
        var member = NewMember();
        member.Suspend(Now);

        member.Reactivate(Now).IsSuccess.ShouldBeTrue();

        member.CanBookAt(Now.AddDays(1)).ShouldBeTrue();
    }

    [Fact]
    public void Reactivate_ActiveMember_Fails()
    {
        NewMember().Reactivate(Now).Error.ShouldBe(MemberErrors.NotSuspended);
    }

    [Fact]
    public void RenewMembership_ToALaterDate_ExtendsIt()
    {
        var member = NewMember();
        var newEnd = Now.AddYears(3);

        member.RenewMembership(newEnd, Now).IsSuccess.ShouldBeTrue();

        member.Membership.ValidUntilUtc.ShouldBe(newEnd);
        member.DomainEvents.OfType<MembershipRenewed>().ShouldHaveSingleItem().ValidUntilUtc.ShouldBe(newEnd);
    }

    [Fact]
    public void RenewMembership_ToAnEarlierDate_Fails()
    {
        NewMember().RenewMembership(Now, Now).Error.ShouldBe(MemberErrors.RenewalMustExtendMembership);
    }

    [Fact]
    public void Counters_StartAtZero_AndCountRecordedEvents()
    {
        var member = NewMember();

        member.RecordLateCancellation();
        member.RecordNoShow();
        member.RecordNoShow();

        member.LateCancellationCount.ShouldBe(1);
        member.NoShowCount.ShouldBe(2);
    }

    [Fact]
    public void Register_TrimsTheUserAccountId_SoItMatchesTheIdentityProvider()
    {
        Member.Register(TestGymId, "  kc-123 ", "Sam Cruz", SamsEmail, OneYear, Now).Value.ExternalUserId.ShouldBe("kc-123");
    }
}