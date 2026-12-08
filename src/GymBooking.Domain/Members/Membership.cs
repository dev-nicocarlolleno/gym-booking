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

    /// <summary>
    /// Returns a new membership that ends later. A renewal while still active keeps the start.
    /// A renewal after the membership lapsed starts at <paramref name="now"/>, so the gap is not covered.
    /// </summary>
    public Result<Membership> RenewUntil(DateTimeOffset validUntilUtc, DateTimeOffset now)
    {
        if (validUntilUtc <= ValidUntilUtc || validUntilUtc <= now)
        {
            return MemberErrors.RenewalMustExtendMembership;
        }

        var start = now >= ValidUntilUtc ? now.ToUniversalTime() : ValidFromUtc;
        return new Membership(start, validUntilUtc.ToUniversalTime());
    }
}