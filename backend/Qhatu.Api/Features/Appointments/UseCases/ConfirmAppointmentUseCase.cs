using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Appointments.UseCases;

/// <summary>Caso de uso de confirmación de cita por el vendedor (`Pending` -> `Confirmed`).</summary>
public interface IConfirmAppointmentUseCase
{
    /// <summary>Confirma la cita validando `xmin` y anti-solapamiento `23P01`.</summary>
    Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        ConfirmAppointmentRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IConfirmAppointmentUseCase" />
public sealed class ConfirmAppointmentUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IRealtimeNotifier realtimeNotifier,
    ISecurityAuditWriter auditWriter) : IConfirmAppointmentUseCase
{
    /// <inheritdoc />
    public async Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        ConfirmAppointmentRequest request,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var (appointment, buyerId, isForbidden) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var appt = await db.Appointments
                .Include(a => a.Order)
                .FirstOrDefaultAsync(a => a.Id == appointmentId, innerCt)
                ?? throw new NotFoundException("APPOINTMENT_NOT_FOUND", "La cita solicitada no existe.");

            if (appt.SellerId != sellerId)
            {
                return ((Appointment?)null, Guid.Empty, true);
            }

            db.Entry(appt).Property(a => a.Version).OriginalValue = request.Version;

            appt.Confirm();
            var previousOrderStatus = appt.Order.Status;
            appt.Order.Status = OrderStatus.Confirmed;

            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                UniversityId = universityId,
                OrderId = appt.OrderId,
                PreviousStatus = previousOrderStatus,
                NewStatus = OrderStatus.Confirmed,
                ActorId = sellerId,
                CreatedAt = now
            });

            await db.SaveChangesAsync(innerCt);
            return ((Appointment?)appt, appt.Order.BuyerId, false);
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

            throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para confirmar esta cita.");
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
