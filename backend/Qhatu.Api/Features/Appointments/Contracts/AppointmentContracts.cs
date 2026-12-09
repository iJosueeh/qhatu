using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Appointments.Contracts;

/// <summary>Solicitud de confirmación de cita por el vendedor.</summary>
public sealed record ConfirmAppointmentRequest
{
    /// <summary>Token de concurrencia optimista (`xmin`).</summary>
    public required uint Version { get; init; }
}

/// <summary>Solicitud de validación presencial de entrega con código OTP/QR.</summary>
public sealed record CompleteAppointmentOtpRequest
{
    /// <summary>Código OTP/QR mostrado por el comprador.</summary>
    [Required, MinLength(4), MaxLength(32)]
    public required string OtpQrCode { get; init; }

    /// <summary>Token de concurrencia optimista (`xmin`).</summary>
    public required uint Version { get; init; }
}

/// <summary>Solicitud de reporte de inasistencia (No-Show) tras vencer el bloque horario.</summary>
public sealed record ReportNoShowRequest
{
    /// <summary>Motivo opcional del reporte.</summary>
    [MaxLength(200)]
    public string? Reason { get; init; }

    /// <summary>Token de concurrencia optimista (`xmin`).</summary>
    public required uint Version { get; init; }
}

/// <summary>Estado actualizado de la cita presencial.</summary>
public sealed record AppointmentResponse(
    Guid Id,
    Guid OrderId,
    Guid MeetingPointId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    AppointmentStatus Status,
    short FailedAttempts,
    uint Version);
