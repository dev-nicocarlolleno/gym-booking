using GymBooking.Application.Abstractions.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence;

internal sealed class EfUnitOfWork(GymBookingDbContext db) : IUnitOfWork
{
    // SQL Server error numbers for a duplicate key in a unique index or constraint.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException("Another request changed the same data first.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // A parallel request won a unique rule (for example one active booking per member).
            // Retrying on fresh data turns this into the domain's own answer.
            throw new ConcurrencyConflictException("A parallel request created conflicting data.", exception);
        }
    }

    public void DiscardChanges() => db.ChangeTracker.Clear();
}