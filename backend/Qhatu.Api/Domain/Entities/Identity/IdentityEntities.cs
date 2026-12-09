using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Entities.Tenancy;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Api.Domain.Entities.Identity;

/// <summary>Cuenta de usuario autenticada en Qhatu.</summary>
public sealed class User
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Correo institucional normalizado.</summary>
    public InstitutionalEmail InstitutionalEmail { get; set; }

    /// <summary>Indica si el correo institucional fue verificado.</summary>
    public bool EmailVerified { get; set; }

    /// <summary>Hash Argon2id de la contraseña.</summary>
    public required string PasswordHash { get; set; }

    /// <summary>Rol del usuario (`Student` o `Admin`).</summary>
    public UserRole Role { get; set; } = UserRole.Student;

    /// <summary>Indica si la cuenta está activa.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Fecha de aceptación de política de privacidad (Ley 29733).</summary>
    public DateTimeOffset PrivacyAcceptedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Versión de términos aceptados.</summary>
    public string TermsVersion { get; set; } = "1.0";

    /// <summary>Fecha de anonimización ARCO si la cuenta fue eliminada.</summary>
    public DateTimeOffset? AnonymizedAt { get; set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Perfil estudiantil asociado 1:1.</summary>
    public StudentProfile? StudentProfile { get; set; }
}

/// <summary>Perfil estudiantil vinculado a una universidad y sede predeterminada.</summary>
public sealed class StudentProfile
{
    /// <summary>Identificador del usuario (PK y FK a users.id).</summary>
    public Guid UserId { get; init; }

    /// <summary>Identificador de la universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Código universitario del estudiante.</summary>
    public StudentCode StudentCode { get; set; }

    /// <summary>Nombre completo del estudiante.</summary>
    public required string FullName { get; set; }

    /// <summary>Carrera profesional.</summary>
    public required string Career { get; set; }

    /// <summary>Sede predeterminada del estudiante.</summary>
    public Guid DefaultCampusId { get; set; }

    /// <summary>Puntaje de reputación (0.00 a 5.00).</summary>
    public decimal ReputationScore { get; set; } = 5.00m;

    /// <summary>Contador de inasistencias (No-Shows).</summary>
    public int MissedAppointments { get; set; }

    /// <summary>Fecha límite de suspensión temporal si acumuló 2+ No-Shows.</summary>
    public DateTimeOffset? BlockedUntil { get; set; }

    /// <summary>Cuenta de usuario asociada.</summary>
    public User User { get; set; } = null!;

    /// <summary>Universidad asociada.</summary>
    public University University { get; set; } = null!;

    /// <summary>Sede predeterminada.</summary>
    public Campus DefaultCampus { get; set; } = null!;

    /// <summary>Aplica penalización por inasistencia (No-Show) y suspende 7 días al alcanzar 2 faltas.</summary>
    public void ApplyNoShowPenalty(DateTimeOffset now)
    {
        MissedAppointments += 1;
        ReputationScore = Math.Max(0.00m, ReputationScore - 0.50m);
        if (MissedAppointments >= 2)
        {
            BlockedUntil = now.AddDays(7);
        }
    }
}

/// <summary>Token temporal para verificación de correo o restablecimiento de contraseña.</summary>
public sealed class VerificationToken
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Usuario propietario del token.</summary>
    public Guid UserId { get; set; }

    /// <summary>Tipo de token (`EmailVerification` o `PasswordReset`).</summary>
    public TokenType TokenType { get; set; }

    /// <summary>Hash SHA-256 en formato hexadecimal (64 caracteres).</summary>
    public required string TokenHash { get; set; }

    /// <summary>Fecha de expiración del token.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Fecha de uso si ya fue consumido.</summary>
    public DateTimeOffset? UsedAt { get; set; }

    /// <summary>Fecha de creación.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario asociado.</summary>
    public User User { get; set; } = null!;

    /// <summary>Valida vigencia y marca el token como consumido.</summary>
    public void Consume(DateTimeOffset now)
    {
        if (UsedAt.HasValue || ExpiresAt <= now)
        {
            throw new ConflictException(
                "EXPIRED_OR_USED_TOKEN",
                "El token ya fue utilizado o ha expirado.");
        }

        UsedAt = now;
    }
}

/// <summary>Registro append-only de auditoría de seguridad sin PII cruda.</summary>
public sealed class SecurityAuditLog
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Universidad asociada al evento (si aplica).</summary>
    public Guid? UniversityId { get; set; }

    /// <summary>Usuario asociado al evento (si aplica).</summary>
    public Guid? UserId { get; set; }

    /// <summary>Tipo de evento de seguridad.</summary>
    public required string EventType { get; set; }

    /// <summary>Tipo de recurso afectado.</summary>
    public string? ResourceType { get; set; }

    /// <summary>Identificador del recurso afectado.</summary>
    public Guid? ResourceId { get; set; }

    /// <summary>Resultado del evento (`Success`, `Denied`, `Blocked`, `Failure`).</summary>
    public SecurityAuditOutcome Outcome { get; set; }

    /// <summary>Hash HMAC-SHA256 de la dirección IP.</summary>
    public string? IpHash { get; set; }

    /// <summary>Metadatos adicionales JSON sin PII.</summary>
    public string? Metadata { get; set; }

    /// <summary>Fecha de registro del evento.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
