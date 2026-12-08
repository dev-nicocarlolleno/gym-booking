using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;

namespace GymBooking.Application.UnitTests.Fakes;

/// <summary>Hand-written fakes: plain dictionaries, readable, and they never break on refactoring.</summary>
internal sealed class FakeGymRepository : IGymRepository
{
    public Dictionary<GymId, Gym> Items { get; } = [];

    public Task<Gym?> GetByIdAsync(GymId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.GetValueOrDefault(id));
}

internal sealed class FakeMemberRepository : IMemberRepository
{
    public Dictionary<MemberId, Member> Items { get; } = [];

    public int GetByIdsCalls { get; private set; }

    public Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.GetValueOrDefault(id));

    public Task<IReadOnlyList<Member>> GetByIdsAsync(IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken)
    {
        GetByIdsCalls++;
        IReadOnlyList<Member> found = [.. ids.Select(Items.GetValueOrDefault).OfType<Member>()];
        return Task.FromResult(found);
    }
}

internal sealed class FakeClassSessionRepository : IClassSessionRepository
{
    public Dictionary<ClassSessionId, ClassSession> Items { get; } = [];

    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.GetValueOrDefault(id));

    public void Add(ClassSession classSession) => Items[classSession.Id] = classSession;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public int DiscardCount { get; private set; }

    /// <summary>How many of the next saves should fail with a concurrency conflict.</summary>
    public int ConflictsToThrow { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;

        if (ConflictsToThrow > 0)
        {
            ConflictsToThrow--;
            throw new ConcurrencyConflictException();
        }

        return Task.CompletedTask;
    }

    public void DiscardChanges() => DiscardCount++;
}