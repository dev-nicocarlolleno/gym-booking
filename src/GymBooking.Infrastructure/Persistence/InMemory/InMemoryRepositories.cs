using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Infrastructure.Persistence.InMemory;

internal sealed class InMemoryGymRepository(InMemoryStore store, InMemoryRequestLock requestLock) : IGymRepository
{
    public async Task<Gym?> GetByIdAsync(GymId id, CancellationToken cancellationToken)
    {
        await requestLock.EnterAsync(cancellationToken);
        return store.Gyms.GetValueOrDefault(id);
    }
}

internal sealed class InMemoryMemberRepository(InMemoryStore store, InMemoryRequestLock requestLock) : IMemberRepository
{
    public async Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken)
    {
        await requestLock.EnterAsync(cancellationToken);
        return store.Members.GetValueOrDefault(id);
    }

    public async Task<IReadOnlyList<Member>> GetByIdsAsync(IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken)
    {
        await requestLock.EnterAsync(cancellationToken);
        return [.. ids.Select(store.Members.GetValueOrDefault).OfType<Member>()];
    }
}

internal sealed class InMemoryClassSessionRepository(InMemoryStore store, InMemoryRequestLock requestLock) : IClassSessionRepository
{
    public async Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken)
    {
        await requestLock.EnterAsync(cancellationToken);
        return store.ClassSessions.GetValueOrDefault(id);
    }

    /// <summary>Only called after a repository load in the same request, so the request lock is already held.</summary>
    public void Add(ClassSession classSession)
    {
        ArgumentNullException.ThrowIfNull(classSession);
        store.ClassSessions[classSession.Id] = classSession;
    }
}

/// <summary>
/// Objects in the store are changed in place, so there is nothing to save, and nothing to roll back
/// on failure. That is safe only because domain methods check every rule before changing anything.
/// </summary>
internal sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}