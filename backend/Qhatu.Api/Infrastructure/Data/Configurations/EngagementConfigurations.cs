using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qhatu.Api.Domain.Entities.Engagement;

namespace Qhatu.Api.Infrastructure.Data.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Message).IsRequired();
        builder.Property(x => x.IsRead).HasDefaultValue(false).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("reviews");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.OrderId, x.ProductId, x.AuthorId }).IsUnique();
        builder.Property(x => x.Rating).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
        builder.HasOne(x => x.ParentReview).WithMany().HasForeignKey(x => x.ParentReviewId);
    }
}
