namespace Qhatu.Api.Infrastructure.Realtime;

/// <summary>
/// Seam de notificaciones en tiempo real.
/// Fase 1: NullRealtimeNotifier (no-op sin consumo de RAM).
/// Fase 2: SignalRRealtimeNotifier (Hub + Upstash Redis Backplane).
/// </summary>
public interface IRealtimeNotifier
{
    /// <summary>Notifica al vendedor la creación de un nuevo pedido contraentrega.</summary>
    Task NotifyOrderCreatedAsync(
        Guid universityId,
        Guid sellerId,
        Guid orderId,
        DateTimeOffset occurredAt,
        CancellationToken ct);

    /// <summary>Notifica a comprador y vendedor el cambio de estado de una cita.</summary>
    Task NotifyAppointmentStatusChangedAsync(
        Guid universityId,
        Guid buyerId,
        Guid sellerId,
        Guid appointmentId,
        string newStatus,
        DateTimeOffset occurredAt,
        CancellationToken ct);

    /// <summary>Notifica cambios de stock o disponibilidad de un producto.</summary>
    Task NotifyProductAvailabilityChangedAsync(
        Guid universityId,
        Guid productId,
        string newStatus,
        int stock,
        CancellationToken ct);
}
