using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Products.Contracts;

/// <summary>Imagen asociada a un producto en Cloudflare R2.</summary>
public sealed record ProductImageResponse(
    Guid Id,
    string R2ObjectKey,
    string PublicUrl,
    bool IsPrimary,
    short SortOrder);

/// <summary>Resumen de producto para listados de catálogo y favoritos.</summary>
public sealed record ProductListItemResponse(
    Guid Id,
    string Title,
    decimal Price,
    int Stock,
    ProductStatus Status,
    Guid CategoryId,
    string CategoryName,
    Guid CampusId,
    string CampusName,
    Guid SellerId,
    string SellerName,
    decimal SellerReputation,
    string? PrimaryImageUrl,
    DateTimeOffset CreatedAt);

/// <summary>Detalle completo de un producto con sus imágenes y token de concurrencia.</summary>
public sealed record ProductDetailResponse(
    Guid Id,
    Guid UniversityId,
    string Title,
    string Description,
    decimal Price,
    int Stock,
    ProductStatus Status,
    Guid CategoryId,
    string CategoryName,
    Guid CampusId,
    string CampusName,
    Guid SellerId,
    string SellerName,
    decimal SellerReputation,
    uint Version,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ProductImageResponse> Images);

/// <summary>Solicitud de creación de producto.</summary>
public sealed record CreateProductRequest
{
    /// <summary>Título de la publicación.</summary>
    [Required, MinLength(3), MaxLength(160)]
    public required string Title { get; init; }

    /// <summary>Descripción detallada del producto o servicio.</summary>
    [Required, MinLength(10), MaxLength(4000)]
    public required string Description { get; init; }

    /// <summary>Precio unitario en soles (> 0).</summary>
    [Range(0.10, 99999.99)]
    public required decimal Price { get; init; }

    /// <summary>Stock inicial (>= 0).</summary>
    [Range(0, 10000)]
    public required int Stock { get; init; }

    /// <summary>Categoría del producto.</summary>
    [Required]
    public required Guid CategoryId { get; init; }

    /// <summary>Sede de entrega.</summary>
    [Required]
    public required Guid CampusId { get; init; }

    /// <summary>Estado inicial (Draft o Active).</summary>
    public ProductStatus Status { get; init; } = ProductStatus.Active;
}

/// <summary>Solicitud de actualización de producto con concurrencia optimista (`xmin`).</summary>
public sealed record UpdateProductRequest
{
    /// <summary>Título de la publicación.</summary>
    [Required, MinLength(3), MaxLength(160)]
    public required string Title { get; init; }

    /// <summary>Descripción detallada.</summary>
    [Required, MinLength(10), MaxLength(4000)]
    public required string Description { get; init; }

    /// <summary>Precio unitario (> 0).</summary>
    [Range(0.10, 99999.99)]
    public required decimal Price { get; init; }

    /// <summary>Stock disponible (>= 0).</summary>
    [Range(0, 10000)]
    public required int Stock { get; init; }

    /// <summary>Categoría del producto.</summary>
    [Required]
    public required Guid CategoryId { get; init; }

    /// <summary>Sede de entrega.</summary>
    [Required]
    public required Guid CampusId { get; init; }

    /// <summary>Estado de la publicación.</summary>
    public required ProductStatus Status { get; init; }

    /// <summary>Versión `xmin` para control de concurrencia optimista.</summary>
    public required uint Version { get; init; }
}

/// <summary>Solicitud de URL prefirmada para subida directa a Cloudflare R2.</summary>
public sealed record PresignedUploadRequest
{
    /// <summary>Tipo MIME permitido (`image/jpeg`, `image/png`, `image/webp`).</summary>
    [Required, RegularExpression("^image/(jpeg|png|webp)$")]
    public required string ContentType { get; init; }

    /// <summary>Tamaño del archivo en bytes (máximo 5 MB).</summary>
    [Range(1, 5_242_880)]
    public required long FileSizeBytes { get; init; }
}

/// <summary>Respuesta con URL prefirmada PUT hacia Cloudflare R2.</summary>
public sealed record PresignedUploadResponse(
    string UploadUrl,
    string R2ObjectKey,
    string PublicUrl,
    DateTimeOffset ExpiresAt);

/// <summary>Solicitud de confirmación de imagen ya subida a Cloudflare R2.</summary>
public sealed record ConfirmProductImageRequest
{
    /// <summary>Clave de objeto generada en `presigned-upload`.</summary>
    [Required, MaxLength(300)]
    public required string R2ObjectKey { get; init; }

    /// <summary>URL pública devuelta por `presigned-upload`.</summary>
    [Required, Url, MaxLength(500)]
    public required string PublicUrl { get; init; }

    /// <summary>Indica si será la imagen principal.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>Orden de visualización (1 a 5).</summary>
    [Range(1, 5)]
    public short SortOrder { get; init; } = 1;
}
