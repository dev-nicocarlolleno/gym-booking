using GymBooking.Application.UnitTests.Fakes;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.Extensions.Time.Testing;

namespace GymBooking.Application.UnitTests;

/// <summary>One gym, a fake clock and empty fake repositories, with helpers to add members and sessions.</summary>
internal sealed class TestWorld
{
    public static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    public TestWorld()
    {
        Gym = Gym.Create("Downtown Fitness", "downtown-fitness", "Asia/Manila", BookingPolicy.Default).Value;
        Gyms.Items[Gym.Id] = Gym;
    }

    public FakeTimeProvider Clock { get; } = new(Now);

    public FakeGymRepository Gyms { get; } = new();

    public FakeMemberRepository Members { get; } = new();

    public FakeClassSessionRepository ClassSessions { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public Gym Gym { get; }

    public Member AddMember()
    {
        var member = Member.Register(
            Gym.Id,
            $"user-{Guid.NewGuid():N}",
            "Sam Cruz",
            Email.Create("sam@example.com").Value,
            Membership.Create(Now.AddDays(-30), Now.AddYears(1)).Value,
            Now).Value;

        Members.Items[member.Id] = member;
        return member;
    }

    /// <summary>A session starting one day from now, one hour long.</summary>
    public ClassSession AddSession(int capacity = 10)
    {
        var start = Now.AddDays(1);
        var session = ClassSession.Schedule(
            Gym.Id,
            "Morning Yoga",
            "Alex Rivera",
            TimeSlot.Create(start, start.AddHours(1)).Value,
            Capacity.Create(capacity).Value,
            Now).Value;

        ClassSessions.Items[session.Id] = session;
        return session;
    }
}