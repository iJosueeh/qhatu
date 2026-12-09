namespace Qhatu.Api.Infrastructure.Realtime;

/// <summary>Adaptador no-op para la Fase 1 (MVP) sin WebSockets ni sobrecarga de memoria.</summary>
public sealed class NullRealtimeNotifier : IRealtimeNotifier
{
    /// <inheritdoc />
    public Task NotifyOrderCreatedAsync(
        Guid universityId,
        Guid sellerId,
        Guid orderId,
        DateTimeOffset occurredAt,
        CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public Task NotifyAppointmentStatusChangedAsync(
        Guid universityId,
        Guid buyerId,
        Guid sellerId,
        Guid appointmentId,
        string newStatus,
        DateTimeOffset occurredAt,
        CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public Task NotifyProductAvailabilityChangedAsync(
        Guid universityId,
        Guid productId,
        string newStatus,
        int stock,
        CancellationToken ct) => Task.CompletedTask;
}
