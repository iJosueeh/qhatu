using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Account.Contracts;

/// <summary>Solicitud de actualización de perfil estudiantil (Rectificación ARCO).</summary>
public sealed record UpdateProfileRequest
{
    /// <summary>Nombre completo del estudiante.</summary>
    [Required, MinLength(3), MaxLength(150)]
    public required string FullName { get; init; }

    /// <summary>Carrera profesional.</summary>
    [Required, MinLength(2), MaxLength(120)]
    public required string Career { get; init; }

    /// <summary>Nueva sede predeterminada.</summary>
    [Required]
    public required Guid DefaultCampusId { get; init; }
}

/// <summary>Confirmación explícita de contraseña para anonimizar la cuenta.</summary>
public sealed record DeleteAccountRequest
{
    /// <summary>Contraseña actual del usuario.</summary>
    [Required, MinLength(1), MaxLength(128)]
    public required string ConfirmPassword { get; init; }
}

/// <summary>Resumen exportable de una orden en la que participó el estudiante.</summary>
public sealed record ExportedOrderSummary(
    Guid OrderId,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    decimal Total,
    DateTimeOffset CreatedAt);

/// <summary>Resumen exportable de una penalización.</summary>
public sealed record ExportedPenaltySummary(
    Guid PenaltyId,
    string Reason,
    decimal ScoreDelta,
    DateTimeOffset? BlockedUntil,
    DateTimeOffset CreatedAt);

/// <summary>Paquete estructurado de datos personales del estudiante (ARCO).</summary>
public sealed record AccountDataExportResponse(
    Guid UserId,
    Guid UniversityId,
    string InstitutionalEmail,
    bool EmailVerified,
    string StudentCode,
    string FullName,
    string Career,
    Guid DefaultCampusId,
    decimal ReputationScore,
    int MissedAppointments,
    DateTimeOffset PrivacyAcceptedAt,
    string TermsVersion,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ExportedOrderSummary> Orders,
    IReadOnlyList<ExportedPenaltySummary> Penalties);
