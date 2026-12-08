using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Persistence.Seeding;

public static class DatabaseInitializer
{
    /// <summary>
    /// Development only: applies pending migrations and, on an empty database, adds one gym with a
    /// few members and classes so the API has something to work with. Never called in production,
    /// where migrations run as a deployment step.
    /// </summary>
    public static async Task InitializeDevelopmentDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();

        await db.Database.MigrateAsync(cancellationToken);

        if (await db.Gyms.AnyAsync(cancellationToken))
        {
            return;
        }

        var gym = Gym.Create("Downtown Fitness", "downtown-fitness", "Asia/Manila", BookingPolicy.Default).Value;
        db.Gyms.Add(gym);

        var membership = Membership.Create(now.AddDays(-30), now.AddYears(1)).Value;
        foreach (var (name, email) in new[] { ("Sam Cruz", "sam@example.com"), ("Alex Reyes", "alex@example.com"), ("Jo Tan", "jo@example.com") })
        {
            db.Members.Add(Member.Register(gym.Id, $"seed-{email}", name, Email.Create(email).Value, membership, now).Value);
        }

        var tomorrow = new DateTimeOffset(now.UtcDateTime.Date.AddDays(1), TimeSpan.Zero);
        foreach (var (title, instructor, hourUtc, capacity) in new[] { ("Morning Yoga", "Alex Rivera", 23, 12), ("Spin", "Jo Tan", 10, 2), ("Strength Basics", "Sam Lee", 11, 8) })
        {
            var start = tomorrow.AddHours(hourUtc);
            var slot = TimeSlot.Create(start, start.AddHours(1)).Value;
            db.ClassSessions.Add(ClassSession.Schedule(gym.Id, title, instructor, slot, Capacity.Create(capacity).Value, now).Value);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}