using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Appointments.UseCases;

/// <summary>Caso de uso de reporte de inasistencia (No-Show) con restauración de stock y penalización.</summary>
public interface IReportNoShowUseCase
{
    /// <summary>Marca la cita como NoShow, cancela el pedido, restaura stock y penaliza al comprador.</summary>
    Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        ReportNoShowRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IReportNoShowUseCase" />
public sealed class ReportNoShowUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IProductStockStore stockStore,
    ICatalogCacheService catalogCache,
    IRealtimeNotifier realtimeNotifier,
    ISecurityAuditWriter auditWriter) : IReportNoShowUseCase
{
    /// <inheritdoc />
    public async Task<AppointmentResponse> ExecuteAsync(
        Guid appointmentId,
        Guid sellerId,
        Guid universityId,
        string? clientIp,
        ReportNoShowRequest request,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var (appointment, buyerId, restoredItems, isForbidden) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var appt = await db.Appointments
                .Include(a => a.Order)
                .ThenInclude(o => o.Items)
                .FirstOrDefaultAsync(a => a.Id == appointmentId, innerCt)
                ?? throw new NotFoundException("APPOINTMENT_NOT_FOUND", "La cita solicitada no existe.");

            if (appt.SellerId != sellerId)
            {
                return ((Appointment?)null, Guid.Empty, (IReadOnlyList<RestoredProductResult>)[], true);
            }

            db.Entry(appt).Property(a => a.Version).OriginalValue = request.Version;
            appt.MarkNoShow(now);

            var prevStatus = appt.Order.Status;
            appt.Order.Status = OrderStatus.Cancelled;

            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                UniversityId = universityId,
                OrderId = appt.OrderId,
                PreviousStatus = prevStatus,
                NewStatus = OrderStatus.Cancelled,
                ActorId = sellerId,
                Reason = request.Reason?.Trim() ?? "Inasistencia del comprador (NoShow)",
                CreatedAt = now
            });

            var restored = await stockStore.RestoreStockAsync(
                universityId,
                appt.Order.Items.Select(i => (i.ProductId, i.Quantity)).ToList(),
                innerCt);

            var buyerProfile = await db.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.UserId == appt.Order.BuyerId, innerCt)
                ?? throw new NotFoundException("BUYER_NOT_FOUND", "No se encontró el perfil del comprador.");

            buyerProfile.ApplyNoShowPenalty(now);

            db.UserPenalties.Add(new UserPenalty
            {
                UniversityId = universityId,
                UserId = appt.Order.BuyerId,
                AppointmentId = appt.Id,
                Reason = request.Reason?.Trim() ?? "Inasistencia a cita confirmada",
                ScoreDelta = -0.50m,
                BlockedUntil = buyerProfile.MissedAppointments >= 2 ? buyerProfile.BlockedUntil : null,
                CreatedAt = now
            });

            await db.SaveChangesAsync(innerCt);
            return ((Appointment?)appt, appt.Order.BuyerId, restored, false);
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

            throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para reportar esta cita.");
        }

        // Post-commit: invalidación de caché, auditoría y seam realtime
        foreach (var group in restoredItems.GroupBy(r => new { r.CampusId, r.CategoryId }))
        {
            await catalogCache.InvalidateCampusAsync(universityId, group.Key.CampusId, group.Key.CategoryId, ct);
        }

        await auditWriter.WriteAsync(
            "NoShowReported",
            SecurityAuditOutcome.Success,
            universityId: universityId,
            userId: sellerId,
            resourceType: "Appointment",
            resourceId: appointmentId,
            clientIp: clientIp,
            ct: ct);

        await realtimeNotifier.NotifyAppointmentStatusChangedAsync(
            universityId,
            buyerId,
            sellerId,
            appointment.Id,
            appointment.Status.ToString(),
            now,
            ct);

        foreach (var item in restoredItems)
        {
            await realtimeNotifier.NotifyProductAvailabilityChangedAsync(
                universityId,
                item.ProductId,
                item.NewStatus,
                item.NewStock,
                ct);
        }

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
