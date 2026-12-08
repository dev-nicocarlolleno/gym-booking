using GymBooking.Domain.Abstractions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members.Events;

namespace GymBooking.Domain.Members;

/// <summary>A person who belongs to one gym and books its classes.</summary>
public sealed class Member : AggregateRoot<MemberId>
{
    public const int MaxFullNameLength = 100;
    public const int MaxExternalUserIdLength = 100;

    private Member(MemberId id, GymId gymId, string externalUserId, string fullName, Email email, Membership membership)
        : base(id)
    {
        GymId = gymId;
        ExternalUserId = externalUserId;
        FullName = fullName;
        Email = email;
        Membership = membership;
        Status = MemberStatus.Active;
    }

    /// <summary>For EF Core only. The ORM sets every property after construction.</summary>
    private Member()
    {
        ExternalUserId = null!;
        FullName = null!;
        Email = null!;
        Membership = null!;
    }

    public GymId GymId { get; }

    /// <summary>The user's id at the identity provider (the Keycloak subject).</summary>
    public string ExternalUserId { get; }

    public string FullName { get; private set; }

    public Email Email { get; private set; }

    public Membership Membership { get; private set; }

    public MemberStatus Status { get; private set; }

    /// <summary>Counted from <c>LateCancellationRecorded</c> events, so it is eventually consistent.</summary>
    public int LateCancellationCount { get; private set; }

    /// <summary>Counted from <c>NoShowRecorded</c> events, so it is eventually consistent.</summary>
    public int NoShowCount { get; private set; }

    public static Result<Member> Register(
        GymId gymId,
        string externalUserId,
        string fullName,
        Email email,
        Membership membership,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(membership);

        var userId = externalUserId?.Trim();
        if (string.IsNullOrEmpty(userId) || userId.Length > MaxExternalUserIdLength)
        {
            return MemberErrors.ExternalUserIdRequired;
        }

        var name = fullName?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxFullNameLength)
        {
            return MemberErrors.FullNameRequired;
        }

        var member = new Member(MemberId.New(), gymId, userId, name, email, membership);
        member.Raise(new MemberRegistered(member.Id, gymId, now));

        return member;
    }

    /// <summary>A member can book a class when not suspended and the membership is active when the class starts.</summary>
    public bool CanBookAt(DateTimeOffset sessionStartUtc) =>
        Status == MemberStatus.Active && Membership.IsActiveAt(sessionStartUtc);

    public Result RenewMembership(DateTimeOffset validUntilUtc, DateTimeOffset now)
    {
        var renewed = Membership.RenewUntil(validUntilUtc, now);
        if (renewed.IsFailure)
        {
            return renewed.Error;
        }

        Membership = renewed.Value;
        Raise(new MembershipRenewed(Id, Membership.ValidUntilUtc, now));

        return Result.Success();
    }

    public Result Suspend(DateTimeOffset now)
    {
        if (Status == MemberStatus.Suspended)
        {
            return MemberErrors.AlreadySuspended;
        }

        Status = MemberStatus.Suspended;
        Raise(new MemberSuspended(Id, now));

        return Result.Success();
    }

    public Result Reactivate(DateTimeOffset now)
    {
        if (Status != MemberStatus.Suspended)
        {
            return MemberErrors.NotSuspended;
        }

        Status = MemberStatus.Active;
        Raise(new MemberReactivated(Id, now));

        return Result.Success();
    }

    public void RecordLateCancellation() => LateCancellationCount++;

    public void RecordNoShow() => NoShowCount++;
}