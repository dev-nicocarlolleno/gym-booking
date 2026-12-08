using System.Collections.Concurrent;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Infrastructure.Persistence.InMemory;

/// <summary>
/// Temporary process-wide store so the app starts and runs before EF Core is added (v0.2 step 3).
/// It is replaced, not extended. Requests take turns through <see cref="Gate"/> (see
/// <see cref="InMemoryRequestLock"/>), so two requests never change the same aggregate at once.
/// It cannot roll back: aggregates are changed in place, which is safe only because every domain
/// method checks all its rules before it changes anything.
/// </summary>
internal sealed class InMemoryStore
{
    public SemaphoreSlim Gate { get; } = new(1, 1);

    public ConcurrentDictionary<GymId, Gym> Gyms { get; } = new();

    public ConcurrentDictionary<MemberId, Member> Members { get; } = new();

    public ConcurrentDictionary<ClassSessionId, ClassSession> ClassSessions { get; } = new();
}

/// <summary>
/// Held by one request (one DI scope) from its first repository call until the scope ends,
/// so a whole command (load, change, save) runs without another request in between.
/// </summary>
internal sealed class InMemoryRequestLock(InMemoryStore store) : IDisposable
{
    private bool _held;

    public async Task EnterAsync(CancellationToken cancellationToken)
    {
        if (_held)
        {
            return;
        }

        await store.Gate.WaitAsync(cancellationToken);
        _held = true;
    }

    public void Dispose()
    {
        if (_held)
        {
            _held = false;
            store.Gate.Release();
        }
    }
}