using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qhatu.Api.Domain.Entities.Tenancy;

namespace Qhatu.Api.Infrastructure.Data.Configurations;

internal sealed class UniversityConfiguration : IEntityTypeConfiguration<University>
{
    public void Configure(EntityTypeBuilder<University> builder)
    {
        builder.ToTable("universities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Acronym).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Acronym).IsUnique();
        builder.Property(x => x.AllowedDomains).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(false).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
    }
}

internal sealed class CampusConfiguration : IEntityTypeConfiguration<Campus>
{
    public void Configure(EntityTypeBuilder<Campus> builder)
    {
        builder.ToTable("campuses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(250).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasAlternateKey(x => new { x.UniversityId, x.Id });
        builder.HasOne(x => x.University)
            .WithMany(u => u.Campuses)
            .HasForeignKey(x => x.UniversityId);
    }
}

internal sealed class MeetingPointConfiguration : IEntityTypeConfiguration<MeetingPoint>
{
    public void Configure(EntityTypeBuilder<MeetingPoint> builder)
    {
        builder.ToTable("meeting_points");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(x => new { x.CampusId, x.Code }).IsUnique();
        builder.HasAlternateKey(x => new { x.UniversityId, x.CampusId, x.Id });

        builder.HasOne(x => x.Campus)
            .WithMany(c => c.MeetingPoints)
            .HasPrincipalKey(c => new { c.UniversityId, c.Id })
            .HasForeignKey(x => new { x.UniversityId, x.CampusId });
    }
}
