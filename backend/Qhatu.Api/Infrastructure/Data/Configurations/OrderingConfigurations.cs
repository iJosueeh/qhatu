using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Infrastructure.Data.ValueConverters;

namespace Qhatu.Api.Infrastructure.Data.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("carts");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Property(x => x.UpdatedAt).IsRequired();

        builder.HasOne(x => x.User).WithOne().HasForeignKey<Cart>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("cart_items");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        builder.Property(x => x.Quantity).IsRequired();

        builder.HasOne(x => x.Cart).WithMany(c => c.Items).HasForeignKey(x => x.CartId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SellerAvailabilityConfiguration : IEntityTypeConfiguration<SellerAvailability>
{
    public void Configure(EntityTypeBuilder<SellerAvailability> builder)
    {
        builder.ToTable("seller_availabilities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DayOfWeek).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();

        builder.ComplexProperty(x => x.Slot, slot =>
        {
            slot.Property(s => s.StartTime).HasColumnName("start_time").IsRequired();
            slot.Property(s => s.EndTime).HasColumnName("end_time").IsRequired();
        });

        builder.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Campus)
            .WithMany()
            .HasPrincipalKey(c => new { c.UniversityId, c.Id })
            .HasForeignKey(x => new { x.UniversityId, x.CampusId });
    }
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Total)
            .HasConversion<QhatuValueConverters.MoneyConverter>()
            .HasPrecision(10, 2)
            .IsRequired();
        builder.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(25).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasAlternateKey(x => new { x.UniversityId, x.SellerId, x.Id });

        builder.HasOne(x => x.University).WithMany().HasForeignKey(x => x.UniversityId);
        builder.HasOne(x => x.Campus)
            .WithMany()
            .HasPrincipalKey(c => new { c.UniversityId, c.Id })
            .HasForeignKey(x => new { x.UniversityId, x.CampusId });
        builder.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        builder.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).IsRequired();
        builder.Property(x => x.UnitPrice)
            .HasConversion<QhatuValueConverters.MoneyConverter>()
            .HasPrecision(10, 2)
            .IsRequired();

        builder.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("order_status_history");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PreviousStatus).HasConversion<string>().HasMaxLength(25);
        builder.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(25).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(250);
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.Order).WithMany(o => o.StatusHistory).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId);
    }
}

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.OrderId).IsUnique();

        builder.Property(x => x.StartsAt).IsRequired();
        builder.Property(x => x.EndsAt).IsRequired();
        builder.Property(x => x.OtpHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.OtpCiphertext).IsRequired();
        builder.Property(x => x.OtpExpiresAt).IsRequired();
        builder.Property(x => x.FailedAttempts).HasDefaultValue((short)0).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        builder.HasOne(x => x.Order)
            .WithOne(o => o.Appointment)
            .HasPrincipalKey<Order>(o => new { o.UniversityId, o.SellerId, o.Id })
            .HasForeignKey<Appointment>(x => new { x.UniversityId, x.SellerId, x.OrderId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MeetingPoint)
            .WithMany()
            .HasPrincipalKey(mp => new { mp.UniversityId, mp.CampusId, mp.Id })
            .HasForeignKey(x => new { x.UniversityId, x.CampusId, x.MeetingPointId });
    }
}

internal sealed class UserPenaltyConfiguration : IEntityTypeConfiguration<UserPenalty>
{
    public void Configure(EntityTypeBuilder<UserPenalty> builder)
    {
        builder.ToTable("user_penalties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ScoreDelta).HasPrecision(3, 2).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Appointment).WithMany().HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.SetNull);
    }
}
