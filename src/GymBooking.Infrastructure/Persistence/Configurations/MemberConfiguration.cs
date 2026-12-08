using GymBooking.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymBooking.Infrastructure.Persistence.Configurations;

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");
        builder.HasKey(member => member.Id);
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.Property(member => member.GymId);

        builder.Property(member => member.ExternalUserId).HasMaxLength(Member.MaxExternalUserIdLength);
        builder.HasIndex(member => new { member.GymId, member.ExternalUserId }).IsUnique();

        builder.Property(member => member.FullName).HasMaxLength(Member.MaxFullNameLength);

        // The default SQL Server collation is case-insensitive, matching how Email compares.
        builder.Property(member => member.Email)
            .HasConversion(email => email.Value, value => Email.Create(value).Value)
            .HasMaxLength(Email.MaxLength);
        builder.HasIndex(member => new { member.GymId, member.Email }).IsUnique();

        builder.ComplexProperty(member => member.Membership, membership =>
        {
            membership.Property(m => m.ValidFromUtc).HasColumnName("MembershipValidFromUtc");
            membership.Property(m => m.ValidUntilUtc).HasColumnName("MembershipValidUntilUtc");
        });
        builder.Property(member => member.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property<byte[]>(GymBookingDbContext.RowVersion).IsRowVersion();
        builder.Ignore(member => member.DomainEvents);
    }
}