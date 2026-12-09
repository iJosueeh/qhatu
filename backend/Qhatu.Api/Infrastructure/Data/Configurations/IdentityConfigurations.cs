using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Infrastructure.Data.ValueConverters;

namespace Qhatu.Api.Infrastructure.Data.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InstitutionalEmail)
            .HasConversion<QhatuValueConverters.InstitutionalEmailConverter>()
            .HasMaxLength(180)
            .IsRequired();
        builder.HasIndex(x => x.InstitutionalEmail).IsUnique();

        builder.Property(x => x.EmailVerified).HasDefaultValue(false).IsRequired();
        builder.Property(x => x.PasswordHash).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(x => x.PrivacyAcceptedAt).IsRequired();
        builder.Property(x => x.TermsVersion).HasMaxLength(20).HasDefaultValue("1.0").IsRequired();
        builder.Property(x => x.AnonymizedAt);
        builder.Property(x => x.CreatedAt).IsRequired();
    }
}

internal sealed class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable("student_profiles");
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.StudentCode)
            .HasConversion<QhatuValueConverters.StudentCodeConverter>()
            .HasMaxLength(30)
            .IsRequired();
        builder.HasIndex(x => new { x.UniversityId, x.StudentCode }).IsUnique();

        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Career).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ReputationScore).HasPrecision(3, 2).HasDefaultValue(5.00m).IsRequired();
        builder.Property(x => x.MissedAppointments).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.BlockedUntil);

        builder.HasOne(x => x.User)
            .WithOne(u => u.StudentProfile)
            .HasForeignKey<StudentProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.University)
            .WithMany()
            .HasForeignKey(x => x.UniversityId);

        builder.HasOne(x => x.DefaultCampus)
            .WithMany()
            .HasPrincipalKey(c => new { c.UniversityId, c.Id })
            .HasForeignKey(x => new { x.UniversityId, x.DefaultCampusId });
    }
}

internal sealed class VerificationTokenConfiguration : IEntityTypeConfiguration<VerificationToken>
{
    public void Configure(EntityTypeBuilder<VerificationToken> builder)
    {
        builder.ToTable("verification_tokens");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.UsedAt);
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SecurityAuditLogConfiguration : IEntityTypeConfiguration<SecurityAuditLog>
{
    public void Configure(EntityTypeBuilder<SecurityAuditLog> builder)
    {
        builder.ToTable("security_audit_logs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EventType).HasMaxLength(60).IsRequired();
        builder.Property(x => x.ResourceType).HasMaxLength(40);
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.IpHash).HasMaxLength(64);
        builder.Property(x => x.Metadata).HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).IsRequired();
    }
}
