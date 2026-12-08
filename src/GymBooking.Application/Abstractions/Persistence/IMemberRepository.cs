using GymBooking.Domain.Members;

namespace GymBooking.Application.Abstractions.Persistence;

public interface IMemberRepository
{
    Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken);

    /// <summary>Loads several members at once, for example everyone on a session's waitlist. Unknown ids are skipped.</summary>
    Task<IReadOnlyList<Member>> GetByIdsAsync(IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken);
}