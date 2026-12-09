using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Auth.Contracts;

/// <summary>Solicitud de registro de estudiante universitario.</summary>
public sealed record RegisterRequest : IValidatableObject
{
    /// <summary>Correo institucional (ej. u20201234@utp.edu.pe).</summary>
    [Required, EmailAddress, MaxLength(180)]
    public required string InstitutionalEmail { get; init; }

    /// <summary>Contraseña de acceso (mínimo 8 caracteres).</summary>
    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }

    /// <summary>Código universitario del estudiante.</summary>
    [Required, MinLength(4), MaxLength(30)]
    public required string StudentCode { get; init; }

    /// <summary>Nombre completo del estudiante.</summary>
    [Required, MinLength(3), MaxLength(150)]
    public required string FullName { get; init; }

    /// <summary>Carrera profesional.</summary>
    [Required, MinLength(2), MaxLength(120)]
    public required string Career { get; init; }

    /// <summary>Sede predeterminada del estudiante.</summary>
    [Required]
    public required Guid DefaultCampusId { get; init; }

    /// <summary>Consentimiento informado de privacidad (Ley N.° 29733).</summary>
    public required bool AcceptPrivacyPolicy { get; init; }

    /// <summary>Versión de términos y política aceptada.</summary>
    [Required, MaxLength(20)]
    public required string TermsVersion { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!AcceptPrivacyPolicy)
        {
            yield return new ValidationResult(
                "Debes aceptar la política de privacidad para registrarte.",
                [nameof(AcceptPrivacyPolicy)]);
        }
    }
}

/// <summary>Respuesta de registro exitoso.</summary>
public sealed record RegisterResponse(
    Guid UserId,
    string InstitutionalEmail,
    bool EmailVerified,
    DateTimeOffset CreatedAt);

/// <summary>Solicitud de verificación de correo institucional.</summary>
public sealed record VerifyEmailRequest
{
    /// <summary>Token de verificación enviado al correo institucional.</summary>
    [Required, MinLength(16), MaxLength(256)]
    public required string Token { get; init; }
}

/// <summary>Solicitud de inicio de sesión.</summary>
public sealed record LoginRequest
{
    /// <summary>Correo institucional.</summary>
    [Required, EmailAddress, MaxLength(180)]
    public required string InstitutionalEmail { get; init; }

    /// <summary>Contraseña de acceso.</summary>
    [Required, MinLength(1), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Solicitud de recuperación de contraseña.</summary>
public sealed record ForgotPasswordRequest
{
    /// <summary>Correo institucional registrado.</summary>
    [Required, EmailAddress, MaxLength(180)]
    public required string InstitutionalEmail { get; init; }
}

/// <summary>Solicitud de restablecimiento de contraseña con token.</summary>
public sealed record ResetPasswordRequest
{
    /// <summary>Token de restablecimiento enviado por correo.</summary>
    [Required, MinLength(16), MaxLength(256)]
    public required string Token { get; init; }

    /// <summary>Nueva contraseña (mínimo 8 caracteres).</summary>
    [Required, MinLength(8), MaxLength(128)]
    public required string NewPassword { get; init; }
}

/// <summary>Información del usuario autenticado y su perfil estudiantil.</summary>
public sealed record CurrentUserResponse(
    Guid UserId,
    Guid UniversityId,
    string InstitutionalEmail,
    bool EmailVerified,
    UserRole Role,
    string StudentCode,
    string FullName,
    string Career,
    Guid DefaultCampusId,
    decimal ReputationScore,
    int MissedAppointments,
    DateTimeOffset? BlockedUntil);

/// <summary>Respuesta de sesión autenticada con Access Token JWT.</summary>
public sealed record AuthSessionResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    CurrentUserResponse User);
