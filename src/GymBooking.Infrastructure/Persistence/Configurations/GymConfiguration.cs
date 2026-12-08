using GymBooking.Domain.Gyms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymBooking.Infrastructure.Persistence.Configurations;

internal sealed class GymConfiguration : IEntityTypeConfiguration<Gym>
{
    public void Configure(EntityTypeBuilder<Gym> builder)
    {
        builder.ToTable("Gyms");
        builder.HasKey(gym => gym.Id);
        builder.Property(gym => gym.Id).ValueGeneratedNever();

        builder.Property(gym => gym.Name).HasMaxLength(Gym.MaxNameLength);
        builder.Property(gym => gym.Slug).HasMaxLength(50);
        builder.HasIndex(gym => gym.Slug).IsUnique();
        builder.Property(gym => gym.TimeZoneId).HasMaxLength(64);

        // Get-only properties are not mapped by convention, so every one is listed explicitly.
        // SQL Server's time type stops at 24 hours, and the booking window is days long, so durations are stored as ticks.
        builder.ComplexProperty(gym => gym.BookingPolicy, policy =>
        {
            policy.Property(p => p.BookingWindow).HasConversion<long>();
            policy.Property(p => p.CancellationCutoff).HasConversion<long>();
            policy.Property(p => p.CheckInOpensBefore).HasConversion<long>();
            policy.Property(p => p.CheckInClosesAfter).HasConversion<long>();
            policy.Property(p => p.MaxWaitlistSize);
        });

        builder.Property<byte[]>(GymBookingDbContext.RowVersion).IsRowVersion();
        builder.Ignore(gym => gym.DomainEvents);
    }
}