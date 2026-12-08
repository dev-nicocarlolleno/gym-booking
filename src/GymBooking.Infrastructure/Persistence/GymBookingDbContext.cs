using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// The write model. One configuration class per aggregate maps it with the fluent API, so the
/// domain types carry no EF attributes. Reads that do not need aggregates project from it directly.
/// </summary>
internal sealed class GymBookingDbContext(DbContextOptions<GymBookingDbContext> options) : DbContext(options)
{
    public const string RowVersion = "RowVersion";

    public DbSet<Gym> Gyms => Set<Gym>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GymBookingDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<GymId>().HaveConversion<GymIdConverter>();
        configurationBuilder.Properties<MemberId>().HaveConversion<MemberIdConverter>();
        configurationBuilder.Properties<ClassSessionId>().HaveConversion<ClassSessionIdConverter>();
        configurationBuilder.Properties<BookingId>().HaveConversion<BookingIdConverter>();
    }
}