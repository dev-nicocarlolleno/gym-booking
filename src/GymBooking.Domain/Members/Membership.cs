using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Members;

/// <summary>A time-based membership. Active from <see cref="ValidFromUtc"/> up to, but not including, <see cref="ValidUntilUtc"/>.</summary>
public sealed record Membership
{
    private Membership(DateTimeOffset validFromUtc, DateTimeOffset validUntilUtc)
    {
        ValidFromUtc = validFromUtc;
        ValidUntilUtc = validUntilUtc;
    }

    public DateTimeOffset ValidFromUtc { get; }

    public DateTimeOffset ValidUntilUtc { get; }

    public static Result<Membership> Create(DateTimeOffset validFromUtc, DateTimeOffset validUntilUtc)
    {
        if (validUntilUtc <= validFromUtc)
        {
            return MemberErrors.InvalidMembershipPeriod;
        }

        return new Membership(validFromUtc.ToUniversalTime(), validUntilUtc.ToUniversalTime());
    }

    public bool IsActiveAt(DateTimeOffset instant) => instant >= ValidFromUtc && instant < ValidUntilUtc;

    /// <summary>Returns a new membership that ends later. The start stays the same.</summary>
    public Result<Membership> RenewUntil(DateTimeOffset validUntilUtc)
    {
        if (validUntilUtc <= ValidUntilUtc)
        {
            return MemberErrors.RenewalMustExtendMembership;
        }

        return new Membership(ValidFromUtc, validUntilUtc.ToUniversalTime());
    }
}