using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Infrastructure.Data.ValueConverters;

namespace Qhatu.Api.Infrastructure.Data.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.Price)
            .HasConversion<QhatuValueConverters.MoneyConverter>()
            .HasPrecision(10, 2)
            .IsRequired();
        builder.Property(x => x.Stock).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        builder.HasOne(x => x.University).WithMany().HasForeignKey(x => x.UniversityId);
        builder.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        builder.HasOne(x => x.Campus)
            .WithMany()
            .HasPrincipalKey(c => new { c.UniversityId, c.Id })
            .HasForeignKey(x => new { x.UniversityId, x.CampusId });
    }
}

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("product_images");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.R2ObjectKey)
            .HasColumnName("r2_object_key")
            .HasConversion<QhatuValueConverters.R2ObjectKeyConverter>()
            .HasMaxLength(300)
            .IsRequired();
        builder.HasIndex(x => x.R2ObjectKey).IsUnique();

        builder.Property(x => x.PublicUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.IsPrimary).HasDefaultValue(false).IsRequired();
        builder.Property(x => x.SortOrder).HasDefaultValue((short)1).IsRequired();
        builder.HasIndex(x => new { x.ProductId, x.SortOrder }).IsUnique();

        builder.HasOne(x => x.Product)
            .WithMany(p => p.Images)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.ToTable("favorites");
        builder.HasKey(x => new { x.UserId, x.ProductId });
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}
