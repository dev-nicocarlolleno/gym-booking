using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Repositories;

internal sealed class GymRepository(GymBookingDbContext db) : IGymRepository
{
    public Task<Gym?> GetByIdAsync(GymId id, CancellationToken cancellationToken) =>
        db.Gyms.FirstOrDefaultAsync(gym => gym.Id == id, cancellationToken);
}

internal sealed class MemberRepository(GymBookingDbContext db) : IMemberRepository
{
    public Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken) =>
        db.Members.FirstOrDefaultAsync(member => member.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Member>> GetByIdsAsync(IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await db.Members.Where(member => ids.Contains(member.Id)).ToListAsync(cancellationToken);
    }
}

internal sealed class ClassSessionRepository(GymBookingDbContext db) : IClassSessionRepository
{
    /// <summary>Bookings are owned by the session, so EF Core loads them with it.</summary>
    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken) =>
        db.ClassSessions.FirstOrDefaultAsync(session => session.Id == id, cancellationToken);

    public void Add(ClassSession classSession) => db.ClassSessions.Add(classSession);
}