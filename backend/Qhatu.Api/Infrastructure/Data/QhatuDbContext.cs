using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Entities.Engagement;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Entities.Tenancy;

namespace Qhatu.Api.Infrastructure.Data;

/// <summary>DbContext principal de Qhatu configurado para PostgreSQL 17, snake_case y RLS.</summary>
public sealed class QhatuDbContext(DbContextOptions<QhatuDbContext> options) : DbContext(options)
{
    /// <summary>Universidades registradas.</summary>
    public DbSet<University> Universities => Set<University>();

    /// <summary>Sedes por universidad.</summary>
    public DbSet<Campus> Campuses => Set<Campus>();

    /// <summary>Puntos de encuentro por sede.</summary>
    public DbSet<MeetingPoint> MeetingPoints => Set<MeetingPoint>();

    /// <summary>Categorías globales.</summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>Cuentas de usuario.</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Perfiles estudiantiles.</summary>
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();

    /// <summary>Tokens de verificación y recuperación.</summary>
    public DbSet<VerificationToken> VerificationTokens => Set<VerificationToken>();

    /// <summary>Bitácora de auditoría de seguridad (append-only).</summary>
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

    /// <summary>Publicaciones de productos.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Imágenes de productos en R2.</summary>
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    /// <summary>Favoritos de estudiantes.</summary>
    public DbSet<Favorite> Favorites => Set<Favorite>();

    /// <summary>Carritos de compra.</summary>
    public DbSet<Cart> Carts => Set<Cart>();

    /// <summary>Ítems de carrito.</summary>
    public DbSet<CartItem> CartItems => Set<CartItem>();

    /// <summary>Bloques horarios de disponibilidad del vendedor.</summary>
    public DbSet<SellerAvailability> SellerAvailabilities => Set<SellerAvailability>();

    /// <summary>Pedidos contraentrega.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Ítems de pedido.</summary>
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    /// <summary>Historial de estados de pedido.</summary>
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();

    /// <summary>Citas presenciales 1:1 con pedido.</summary>
    public DbSet<Appointment> Appointments => Set<Appointment>();

    /// <summary>Penalizaciones por NoShow.</summary>
    public DbSet<UserPenalty> UserPenalties => Set<UserPenalty>();

    /// <summary>Notificaciones (Fase 2).</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>Reseñas de productos (Fase 2).</summary>
    public DbSet<Review> Reviews => Set<Review>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QhatuDbContext).Assembly);
    }
}
