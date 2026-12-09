using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Options;

/// <summary>Configuración de conexión a Redis / Upstash Redis.</summary>
public sealed class RedisOptions
{
    /// <summary>Nombre de la sección en configuración.</summary>
    public const string SectionName = "Redis";

    /// <summary>Cadena de conexión Redis (`localhost:6379` o `rediss://...`).</summary>
    [Required]
    public required string ConnectionString { get; init; }
}
