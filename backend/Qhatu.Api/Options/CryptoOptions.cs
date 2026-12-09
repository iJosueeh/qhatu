using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Options;

/// <summary>Configuración de llaves y peppers criptográficos de la aplicación.</summary>
public sealed class CryptoOptions
{
    /// <summary>Nombre de la sección en configuración.</summary>
    public const string SectionName = "Crypto";

    /// <summary>Pepper activo para HMAC-SHA256 de Refresh Tokens en Redis.</summary>
    [Required, MinLength(32)]
    public required string RefreshTokenPepper { get; init; }

    /// <summary>Pepper anterior opcional para rotación sin downtime de Refresh Tokens.</summary>
    public string? PreviousRefreshTokenPepper { get; init; }

    /// <summary>Pepper activo para HMAC-SHA256 de códigos OTP.</summary>
    [Required, MinLength(32)]
    public required string OtpPepper { get; init; }

    /// <summary>Pepper anterior opcional para rotación sin downtime de OTPs.</summary>
    public string? PreviousOtpPepper { get; init; }

    /// <summary>Llave AES-256 en Base64 (32 bytes) para cifrado autenticado de OTP.</summary>
    [Required, MinLength(32)]
    public required string CurrentAesKey { get; init; }

    /// <summary>Llave AES-256 anterior opcional para descifrado durante rotación.</summary>
    public string? PreviousAesKey { get; init; }

    /// <summary>Pepper para seudonimización HMAC-SHA256 de direcciones IP en auditoría.</summary>
    [Required, MinLength(32)]
    public required string AuditIpPepper { get; init; }
}
