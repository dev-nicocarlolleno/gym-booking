using GymBooking.Domain.ClassSessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymBooking.Infrastructure.Persistence.Configurations;

internal sealed class ClassSessionConfiguration : IEntityTypeConfiguration<ClassSession>
{
    public void Configure(EntityTypeBuilder<ClassSession> builder)
    {
        builder.ToTable("ClassSessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.GymId);
        builder.HasIndex(session => session.GymId);

        builder.Property(session => session.Title).HasMaxLength(ClassSession.MaxTitleLength);
        builder.Property(session => session.InstructorName).HasMaxLength(ClassSession.MaxInstructorNameLength);
        builder.Property(session => session.CancellationReason).HasMaxLength(ClassSession.MaxCancellationReasonLength);
        builder.Property(session => session.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(session => session.Capacity)
            .HasConversion(capacity => capacity.Value, value => Capacity.Create(value).Value);

        builder.ComplexProperty(session => session.TimeSlot, slot =>
        {
            slot.Property(s => s.StartUtc).HasColumnName("StartsAtUtc");
            slot.Property(s => s.EndUtc).HasColumnName("EndsAtUtc");
        });

        // Every ClassSession method sets UpdatedAtUtc, so the session row is updated whenever a
        // booking changes, and this rowversion check protects the whole aggregate.
        builder.Property<byte[]>(GymBookingDbContext.RowVersion).IsRowVersion();
        builder.Ignore(session => session.DomainEvents);

        // Bookings belong to the session: always loaded and saved with it, never on their own.
        builder.OwnsMany(session => session.Bookings, booking =>
        {
            booking.ToTable("Bookings");
            booking.WithOwner().HasForeignKey("ClassSessionId");
            booking.HasKey(b => b.Id);
            booking.Property(b => b.Id).ValueGeneratedNever();
            booking.Property(b => b.MemberId);
            booking.Property(b => b.Sequence);
            booking.Property(b => b.BookedAtUtc);
            booking.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            booking.HasIndex(b => b.MemberId);

            // Second line of defense behind the domain rule: one active booking per member per session.
            booking.HasIndex("ClassSessionId", nameof(Booking.MemberId))
                .IsUnique()
                .HasFilter("[Status] IN ('Confirmed', 'Waitlisted')")
                .HasDatabaseName("UX_Bookings_OneActiveBookingPerMember");
        });
        builder.Navigation(session => session.Bookings).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}