using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Options;

/// <summary>Configuración de emisión y validación de JWT.</summary>
public sealed class JwtOptions : IValidatableObject
{
    /// <summary>Nombre de la sección en configuración.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Emisor esperado de los tokens JWT.</summary>
    [Required]
    public required string Issuer { get; init; }

    /// <summary>Audiencia esperada de los tokens JWT.</summary>
    [Required]
    public required string Audience { get; init; }

    /// <summary>Duración del Access Token en minutos.</summary>
    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    /// <summary>Duración del Refresh Token en días.</summary>
    [Range(1, 30)]
    public int RefreshTokenDays { get; init; } = 7;

    /// <summary>Llaves de firma HMAC-SHA256 con soporte de rotación sin downtime.</summary>
    [Required, MinLength(1)]
    public required IReadOnlyList<JwtSigningKeyOptions> SigningKeys { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SigningKeys.Count(k => k.IsCurrent) != 1)
        {
            yield return new ValidationResult(
                "Debe existir exactamente una llave JWT marcada como IsCurrent = true.",
                [nameof(SigningKeys)]);
        }

        foreach (var key in SigningKeys)
        {
            if (string.IsNullOrWhiteSpace(key.KeyId) || string.IsNullOrWhiteSpace(key.Secret) || key.Secret.Length < 32)
            {
                yield return new ValidationResult(
                    "Cada llave JWT debe tener KeyId y Secret de al menos 32 caracteres.",
                    [nameof(SigningKeys)]);
            }
        }
    }
}

/// <summary>Llave individual de firma JWT.</summary>
public sealed class JwtSigningKeyOptions
{
    /// <summary>Identificador de llave (`kid`).</summary>
    [Required]
    public required string KeyId { get; init; }

    /// <summary>Secreto HMAC (>= 256 bits).</summary>
    [Required, MinLength(32)]
    public required string Secret { get; init; }

    /// <summary>Indica si es la llave activa para emitir nuevos tokens.</summary>
    public bool IsCurrent { get; init; }
}
