using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Entities.Ordering;

namespace Qhatu.Api.Domain.Entities.Engagement;

/// <summary>Notificación in-app para usuario (preparada para Fase 2).</summary>
public sealed class Notification
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Usuario destinatario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Tipo de notificación.</summary>
    public required string Type { get; set; }

    /// <summary>Título breve.</summary>
    public required string Title { get; set; }

    /// <summary>Cuerpo de la notificación.</summary>
    public required string Message { get; set; }

    /// <summary>Indica si fue leída.</summary>
    public bool IsRead { get; set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario destinatario.</summary>
    public User User { get; set; } = null!;
}

/// <summary>Reseña de producto vinculada a una compra entregada (respuestas anidadas en Fase 2).</summary>
public sealed class Review
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Producto reseñado.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Autor de la reseña.</summary>
    public Guid AuthorId { get; set; }

    /// <summary>Pedido que respalda la compra.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Reseña padre para respuestas anidadas (Fase 2).</summary>
    public Guid? ParentReviewId { get; set; }

    /// <summary>Calificación de 1 a 5 estrellas.</summary>
    public short Rating { get; set; }

    /// <summary>Comentario opcional.</summary>
    public string? Comment { get; set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Producto reseñado.</summary>
    public Product Product { get; set; } = null!;

    /// <summary>Autor de la reseña.</summary>
    public User Author { get; set; } = null!;

    /// <summary>Pedido asociado.</summary>
    public Order Order { get; set; } = null!;

    /// <summary>Reseña padre.</summary>
    public Review? ParentReview { get; set; }
}
