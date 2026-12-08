using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence;

internal sealed class EfUnitOfWork(GymBookingDbContext db) : IUnitOfWork
{
    // SQL Server error numbers.
    private const int Deadlock = 1205;
    private const int UniqueIndexViolation = 2601;

    /// <summary>The only unique index a parallel request can hit by racing; others mean bad data.</summary>
    internal const string OneActiveBookingPerMemberIndex = "UX_Bookings_OneActiveBookingPerMember";

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        IncludeSessionRowWhenBookingsChange();

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException("Another request changed the same data first.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sql && IsRace(sql))
        {
            // SQL Server rolled this transaction back, so nothing was saved and rerunning the
            // command on fresh data is safe; it turns into the domain's own answer.
            throw new ConcurrencyConflictException("A parallel request created conflicting data.", exception);
        }
    }

    public void DiscardChanges() => db.ChangeTracker.Clear();

    private static bool IsRace(SqlException exception) =>
        exception.Number == Deadlock
        || (exception.Number == UniqueIndexViolation && exception.Message.Contains(OneActiveBookingPerMemberIndex, StringComparison.Ordinal));

    /// <summary>
    /// The rowversion check only runs when the session row itself is UPDATEd. The domain sets
    /// <see cref="ClassSession.UpdatedAtUtc"/> on every change, but EF Core skips the UPDATE when the
    /// new value equals the stored one (a frozen clock, or two saves in the same clock tick). Marking
    /// it modified whenever a booking changes makes the check independent of the clock value.
    /// </summary>
    private void IncludeSessionRowWhenBookingsChange()
    {
        foreach (var session in db.ChangeTracker.Entries<ClassSession>().Where(entry => entry.State is EntityState.Unchanged or EntityState.Modified))
        {
            var bookingsChanged = session.Entity.Bookings.Any(booking => db.Entry(booking).State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
            if (bookingsChanged)
            {
                session.Property(entity => entity.UpdatedAtUtc).IsModified = true;
            }
        }
    }
}