using System.Collections.Concurrent;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Infrastructure.Persistence.InMemory;

/// <summary>
/// Temporary process-wide store so the app starts and runs before EF Core is added (v0.2 step 3).
/// It has no transactions and no concurrency checks. It is replaced, not extended.
/// </summary>
internal sealed class InMemoryStore
{
    public ConcurrentDictionary<GymId, Gym> Gyms { get; } = new();

    public ConcurrentDictionary<MemberId, Member> Members { get; } = new();

    public ConcurrentDictionary<ClassSessionId, ClassSession> ClassSessions { get; } = new();
}