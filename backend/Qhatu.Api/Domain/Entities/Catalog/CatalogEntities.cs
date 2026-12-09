using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Entities.Tenancy;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Api.Domain.Entities.Catalog;

/// <summary>Categoría global de productos, materiales académicos o servicios.</summary>
public sealed class Category
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Nombre visible de la categoría.</summary>
    public required string Name { get; set; }

    /// <summary>Slug único para URLs y filtros.</summary>
    public required string Slug { get; set; }

    /// <summary>Tipo de categoría (`Product`, `Academic`, `Service`).</summary>
    public CategoryType Type { get; set; }
}

/// <summary>Publicación de producto, material o servicio dentro de una universidad y sede.</summary>
public sealed class Product
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Identificador de la universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Identificador del vendedor.</summary>
    public Guid SellerId { get; set; }

    /// <summary>Identificador de categoría.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Identificador de la sede donde se entrega.</summary>
    public Guid CampusId { get; set; }

    /// <summary>Título de la publicación.</summary>
    public required string Title { get; set; }

    /// <summary>Descripción detallada.</summary>
    public required string Description { get; set; }

    /// <summary>Precio unitario positivo (`numeric(10,2)`).</summary>
    public Money Price { get; set; }

    /// <summary>Stock disponible (>= 0).</summary>
    public int Stock { get; set; }

    /// <summary>Estado del ciclo de vida del producto.</summary>
    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Token de concurrencia optimista mapeado a la columna de sistema `xmin`.</summary>
    public uint Version { get; private set; }

    /// <summary>Universidad propietaria.</summary>
    public University University { get; set; } = null!;

    /// <summary>Usuario vendedor.</summary>
    public User Seller { get; set; } = null!;

    /// <summary>Categoría asociada.</summary>
    public Category Category { get; set; } = null!;

    /// <summary>Sede asociada.</summary>
    public Campus Campus { get; set; } = null!;

    /// <summary>Imágenes asociadas en Cloudflare R2 (máximo 5).</summary>
    public ICollection<ProductImage> Images { get; } = [];
}

/// <summary>Imagen de producto almacenada en Cloudflare R2.</summary>
public sealed class ProductImage
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Producto al que pertenece la imagen.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Clave determinística en el bucket Cloudflare R2.</summary>
    public R2ObjectKey R2ObjectKey { get; set; }

    /// <summary>URL pública servida por R2/CDN.</summary>
    public required string PublicUrl { get; set; }

    /// <summary>Indica si es la imagen principal del producto.</summary>
    public bool IsPrimary { get; set; }

    /// <summary>Orden de visualización (1 a 5).</summary>
    public short SortOrder { get; set; } = 1;

    /// <summary>Producto asociado.</summary>
    public Product Product { get; set; } = null!;
}

/// <summary>Producto guardado en favoritos por un estudiante.</summary>
public sealed class Favorite
{
    /// <summary>Usuario que guarda el favorito.</summary>
    public Guid UserId { get; set; }

    /// <summary>Producto marcado como favorito.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Universidad tenant para RLS.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Fecha de guardado.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario asociado.</summary>
    public User User { get; set; } = null!;

    /// <summary>Producto asociado.</summary>
    public Product Product { get; set; } = null!;
}
