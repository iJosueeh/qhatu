using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Options;

/// <summary>Configuración de almacenamiento de objetos en Cloudflare R2 (S3 compatible).</summary>
public sealed class R2Options
{
    /// <summary>Nombre de la sección en configuración.</summary>
    public const string SectionName = "R2";

    /// <summary>Identificador de cuenta Cloudflare.</summary>
    [Required]
    public required string AccountId { get; init; }

    /// <summary>Access Key ID de Cloudflare R2.</summary>
    [Required]
    public required string AccessKeyId { get; init; }

    /// <summary>Secret Access Key de Cloudflare R2.</summary>
    [Required]
    public required string SecretAccessKey { get; init; }

    /// <summary>Nombre del bucket R2.</summary>
    [Required]
    public required string BucketName { get; init; }

    /// <summary>URL pública base del CDN de imágenes.</summary>
    [Required, Url]
    public required string PublicBaseUrl { get; init; }
}
