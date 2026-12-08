using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Domain.UnitTests;

/// <summary>Builders with sensible defaults, so each test states only what matters to it.</summary>
internal static class TestData
{
    /// <summary>The fixed "now" every test runs at.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Booking opens 7 days ahead, late after 2 hours before start, check-in 30 minutes before to 15 after, waitlist of 2.</summary>
    public static readonly BookingPolicy Policy = BookingPolicy.Create(
        bookingWindow: TimeSpan.FromDays(7),
        cancellationCutoff: TimeSpan.FromHours(2),
        checkInOpensBefore: TimeSpan.FromMinutes(30),
        checkInClosesAfter: TimeSpan.FromMinutes(15),
        maxWaitlistSize: 2).Value;

    /// <summary>The gym every default session and member belongs to, using <see cref="Policy"/>.</summary>
    public static readonly Gym TestGym = NewGym(Policy);

    public static readonly GymId TestGymId = TestGym.Id;

    /// <summary>For cancellations where waitlist promotion is not under test.</summary>
    public static readonly IReadOnlyList<Member> NoMembers = [];

    public static Gym NewGym(BookingPolicy policy) =>
        Gym.Create("Downtown Fitness", "downtown-fitness", "Asia/Manila", policy).Value;

    /// <summary>A session starting one day from <see cref="Now"/>, one hour long.</summary>
    public static ClassSession NewSession(int capacity = 2, DateTimeOffset? start = null, GymId? gymId = null)
    {
        var startUtc = start ?? Now.AddDays(1);

        return ClassSession.Schedule(
            gymId ?? TestGymId,
            "Morning Yoga",
            "Alex Rivera",
            TimeSlot.Create(startUtc, startUtc.AddHours(1)).Value,
            Capacity.Create(capacity).Value,
            Now).Value;
    }

    /// <summary>An active member of <see cref="TestGymId"/> whose membership runs from 30 days ago to a year from now.</summary>
    public static Member NewMember(GymId? gymId = null, Membership? membership = null) =>
        Domain.Members.Member.Register(
            gymId ?? TestGymId,
            $"user-{Guid.NewGuid():N}",
            "Sam Cruz",
            Email.Create("sam@example.com").Value,
            membership ?? Membership.Create(Now.AddDays(-30), Now.AddYears(1)).Value,
            Now).Value;

    public static Booking BookingOf(this ClassSession session, BookingId id) =>
        session.Bookings.Single(booking => booking.Id == id);
}