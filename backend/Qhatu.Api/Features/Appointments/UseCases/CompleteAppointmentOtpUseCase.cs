using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Appointments.UseCases;

/// <summary>Caso de uso de validación presencial OTP/QR para completar la entrega.</summary>
public interface ICompleteAppointmentOtpUseCase
{
    /// <summary>Valida el OTP en tiempo constante, controla intentos fallidos y completa la orden.</summary>
    Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        CompleteAppointmentOtpRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="ICompleteAppointmentOtpUseCase" />
public sealed class CompleteAppointmentOtpUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IOtpCryptoService otpCrypto,
    IRealtimeNotifier realtimeNotifier,
    ISecurityAuditWriter auditWriter) : ICompleteAppointmentOtpUseCase
{
    /// <inheritdoc />
    public async Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        CompleteAppointmentOtpRequest request,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var (appointment, buyerId, completed, failedAttempts, isForbidden) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var appt = await db.Appointments
                .Include(a => a.Order)
                .FirstOrDefaultAsync(a => a.Id == appointmentId, innerCt)
                ?? throw new NotFoundException("APPOINTMENT_NOT_FOUND", "La cita solicitada no existe.");

            if (appt.SellerId != sellerId)
            {
                return ((Appointment?)null, Guid.Empty, false, (short)0, true);
            }

            db.Entry(appt).Property(a => a.Version).OriginalValue = request.Version;

            var otpValid = otpCrypto.VerifyOtp(request.OtpQrCode.Trim(), appt.Id, appt.OtpHash);
            var isCompleted = appt.TryCompleteWithOtp(otpValid, now);

            if (isCompleted)
            {
                var prevStatus = appt.Order.Status;
                appt.Order.Status = OrderStatus.Delivered;

                db.OrderStatusHistories.Add(new OrderStatusHistory
                {
                    UniversityId = universityId,
                    OrderId = appt.OrderId,
                    PreviousStatus = prevStatus,
                    NewStatus = OrderStatus.Delivered,
                    ActorId = sellerId,
                    CreatedAt = now
                });
            }

            await db.SaveChangesAsync(innerCt);
            return ((Appointment?)appt, appt.Order.BuyerId, isCompleted, appt.FailedAttempts, false);
        }, ct);

        if (isForbidden || appointment is null)
        {
            await auditWriter.WriteAsync(
                "AccessDeniedIdor",
                SecurityAuditOutcome.Denied,
                universityId: universityId,
                userId: sellerId,
                resourceType: "Appointment",
                resourceId: appointmentId,
                clientIp: clientIp,
                ct: ct);

            throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para validar esta cita.");
        }

        if (!completed)
        {
            var eventType = failedAttempts >= 5 ? "OtpLocked" : "OtpValidationFailed";
            await auditWriter.WriteAsync(
                eventType,
                SecurityAuditOutcome.Failure,
                universityId: universityId,
                userId: sellerId,
                resourceType: "Appointment",
                resourceId: appointmentId,
                clientIp: clientIp,
                ct: ct);

            if (failedAttempts >= 5)
            {
                throw new ForbiddenException("OTP_LOCKED", "La cita fue bloqueada tras superar el máximo de 5 intentos fallidos.");
            }

            throw new DomainException("INVALID_OTP", "El código OTP ingresado no es correcto.");
        }

        await realtimeNotifier.NotifyAppointmentStatusChangedAsync(
            universityId,
            buyerId,
            sellerId,
            appointment.Id,
            appointment.Status.ToString(),
            now,
            ct);

        return new AppointmentResponse(
            appointment.Id,
            appointment.OrderId,
            appointment.MeetingPointId,
            appointment.StartsAt,
            appointment.EndsAt,
            appointment.Status,
            appointment.FailedAttempts,
            appointment.Version);
    }
}
