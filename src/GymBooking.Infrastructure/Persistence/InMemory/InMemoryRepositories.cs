using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Infrastructure.Persistence.InMemory;

internal sealed class InMemoryGymRepository(InMemoryStore store) : IGymRepository
{
    public Task<Gym?> GetByIdAsync(GymId id, CancellationToken cancellationToken) =>
        Task.FromResult(store.Gyms.GetValueOrDefault(id));
}

internal sealed class InMemoryMemberRepository(InMemoryStore store) : IMemberRepository
{
    public Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken) =>
        Task.FromResult(store.Members.GetValueOrDefault(id));

    public Task<IReadOnlyList<Member>> GetByIdsAsync(IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken)
    {
        IReadOnlyList<Member> found = [.. ids.Select(store.Members.GetValueOrDefault).OfType<Member>()];
        return Task.FromResult(found);
    }
}

internal sealed class InMemoryClassSessionRepository(InMemoryStore store) : IClassSessionRepository
{
    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken) =>
        Task.FromResult(store.ClassSessions.GetValueOrDefault(id));

    public void Add(ClassSession classSession)
    {
        ArgumentNullException.ThrowIfNull(classSession);
        store.ClassSessions[classSession.Id] = classSession;
    }
}

/// <summary>Objects in the store are changed in place, so there is nothing to save yet.</summary>
internal sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}