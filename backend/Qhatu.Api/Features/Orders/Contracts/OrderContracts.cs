using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Orders.Contracts;

/// <summary>Solicitud de checkout single-seller / single-campus con reserva de cita.</summary>
public sealed record CreateOrderRequest : IValidatableObject
{
    /// <summary>Vendedor de los ítems del carrito a confirmar.</summary>
    [Required]
    public required Guid SellerId { get; init; }

    /// <summary>Sede de entrega.</summary>
    [Required]
    public required Guid CampusId { get; init; }

    /// <summary>Punto de encuentro dentro de la sede.</summary>
    [Required]
    public required Guid MeetingPointId { get; init; }

    /// <summary>Inicio propuesto de la cita (ISO-8601 con offset).</summary>
    [Required]
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>Fin propuesto de la cita (ISO-8601 con offset).</summary>
    [Required]
    public required DateTimeOffset EndsAt { get; init; }

    /// <summary>Método de pago contraentrega (`Yape`, `Plin` o `Cash` en Fase 1).</summary>
    [Required]
    public required PaymentMethod PaymentMethod { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndsAt <= StartsAt)
        {
            yield return new ValidationResult(
                "La fecha/hora de fin debe ser posterior al inicio.",
                [nameof(EndsAt)]);
        }
    }
}

/// <summary>Línea de detalle de un pedido confirmado.</summary>
public sealed record OrderItemResponse(
    Guid ProductId,
    string ProductTitle,
    int Quantity,
    decimal UnitPrice);

/// <summary>Resumen de la cita presencial asociada 1:1 al pedido.</summary>
public sealed record AppointmentSummaryResponse(
    Guid AppointmentId,
    Guid MeetingPointId,
    string MeetingPointName,
    string MeetingPointReference,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    AppointmentStatus Status,
    short FailedAttempts,
    uint Version,
    string? OtpCode);

/// <summary>Resumen de pedido para listados de comprador o vendedor.</summary>
public sealed record OrderSummaryResponse(
    Guid Id,
    Guid CampusId,
    string CampusName,
    Guid BuyerId,
    string BuyerName,
    Guid SellerId,
    string SellerName,
    decimal Total,
    PaymentMethod PaymentMethod,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset AppointmentStartsAt,
    AppointmentStatus AppointmentStatus);

/// <summary>Detalle completo de un pedido con ítems y cita presencial.</summary>
public sealed record OrderDetailResponse(
    Guid Id,
    Guid UniversityId,
    Guid CampusId,
    string CampusName,
    Guid BuyerId,
    string BuyerName,
    Guid SellerId,
    string SellerName,
    decimal Total,
    PaymentMethod PaymentMethod,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderItemResponse> Items,
    AppointmentSummaryResponse Appointment);
