using GymBooking.Domain.Abstractions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Domain.Members.Events;

public sealed record MemberRegistered(MemberId MemberId, GymId GymId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record MembershipRenewed(MemberId MemberId, DateTimeOffset ValidUntilUtc, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record MemberSuspended(MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);

public sealed record MemberReactivated(MemberId MemberId, DateTimeOffset OccurredAtUtc)
    : DomainEvent(OccurredAtUtc);