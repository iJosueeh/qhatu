using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Entities.Tenancy;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Api.Domain.Entities.Ordering;

/// <summary>Carrito persistente del estudiante (no reserva ni bloquea stock).</summary>
public sealed class Cart
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Usuario propietario del carrito.</summary>
    public Guid UserId { get; set; }

    /// <summary>Última actualización del carrito.</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario propietario.</summary>
    public User User { get; set; } = null!;

    /// <summary>Ítems contenidos en el carrito.</summary>
    public ICollection<CartItem> Items { get; } = [];
}

/// <summary>Ítem individual dentro de un carrito de compras.</summary>
public sealed class CartItem
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Carrito padre.</summary>
    public Guid CartId { get; set; }

    /// <summary>Producto referenciado.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Cantidad deseada (> 0).</summary>
    public int Quantity { get; set; }

    /// <summary>Carrito padre.</summary>
    public Cart Cart { get; set; } = null!;

    /// <summary>Producto referenciado.</summary>
    public Product Product { get; set; } = null!;
}

/// <summary>Bloque horario recurrente de disponibilidad de un vendedor en una sede.</summary>
public sealed class SellerAvailability
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Identificador del vendedor.</summary>
    public Guid SellerId { get; set; }

    /// <summary>Sede donde atiende en este bloque.</summary>
    public Guid CampusId { get; set; }

    /// <summary>Día de la semana ISO (1 = Lunes .. 7 = Domingo).</summary>
    public short DayOfWeek { get; set; }

    /// <summary>Bloque horario válido (EndTime > StartTime).</summary>
    public TimeSlot Slot { get; set; }

    /// <summary>Indica si el bloque está activo.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Vendedor asociado.</summary>
    public User Seller { get; set; } = null!;

    /// <summary>Sede asociada.</summary>
    public Campus Campus { get; set; } = null!;
}

/// <summary>Pedido contraentrega single-seller y single-campus vinculado 1:1 a una cita.</summary>
public sealed class Order
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Sede de entrega.</summary>
    public Guid CampusId { get; set; }

    /// <summary>Estudiante comprador.</summary>
    public Guid BuyerId { get; set; }

    /// <summary>Estudiante vendedor.</summary>
    public Guid SellerId { get; set; }

    /// <summary>Total calculado exclusivamente server-side (`numeric(10,2)`).</summary>
    public Money Total { get; set; }

    /// <summary>Método de pago acordado.</summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>Estado actual del pedido.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.PendingAppointment;

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Universidad tenant.</summary>
    public University University { get; set; } = null!;

    /// <summary>Sede de entrega.</summary>
    public Campus Campus { get; set; } = null!;

    /// <summary>Comprador.</summary>
    public User Buyer { get; set; } = null!;

    /// <summary>Vendedor.</summary>
    public User Seller { get; set; } = null!;

    /// <summary>Líneas del pedido.</summary>
    public ICollection<OrderItem> Items { get; } = [];

    /// <summary>Historial de transiciones de estado.</summary>
    public ICollection<OrderStatusHistory> StatusHistory { get; } = [];

    /// <summary>Cita presencial asociada 1:1.</summary>
    public Appointment? Appointment { get; set; }
}

/// <summary>Línea de detalle de un pedido con snapshot histórico de precio.</summary>
public sealed class OrderItem
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Pedido padre.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Producto vendido.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Cantidad comprada (> 0).</summary>
    public int Quantity { get; set; }

    /// <summary>Precio unitario vigente al confirmar el pedido.</summary>
    public Money UnitPrice { get; set; }

    /// <summary>Pedido padre.</summary>
    public Order Order { get; set; } = null!;

    /// <summary>Producto vendido.</summary>
    public Product Product { get; set; } = null!;
}

/// <summary>Auditoría inmutable de cambios de estado de un pedido.</summary>
public sealed class OrderStatusHistory
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Pedido auditado.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Estado previo (nulo en la creación inicial).</summary>
    public OrderStatus? PreviousStatus { get; set; }

    /// <summary>Nuevo estado alcanzado.</summary>
    public OrderStatus NewStatus { get; set; }

    /// <summary>Usuario actor que ejecutó la transición.</summary>
    public Guid ActorId { get; set; }

    /// <summary>Motivo opcional (ej. razón de cancelación o NoShow).</summary>
    public string? Reason { get; set; }

    /// <summary>Fecha de transición en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Pedido asociado.</summary>
    public Order Order { get; set; } = null!;

    /// <summary>Actor de la transición.</summary>
    public User Actor { get; set; } = null!;
}

/// <summary>Cita presencial en punto de encuentro con validación OTP/QR y concurrencia `xmin`.</summary>
public sealed class Appointment
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Pedido asociado 1:1.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Vendedor responsable de la entrega.</summary>
    public Guid SellerId { get; set; }

    /// <summary>Sede del punto de encuentro.</summary>
    public Guid CampusId { get; set; }

    /// <summary>Punto de encuentro dentro del campus.</summary>
    public Guid MeetingPointId { get; set; }

    /// <summary>Inicio de la cita en UTC.</summary>
    public DateTimeOffset StartsAt { get; set; }

    /// <summary>Fin de la cita en UTC.</summary>
    public DateTimeOffset EndsAt { get; set; }

    /// <summary>HMAC-SHA256 del código OTP para validación en tiempo constante.</summary>
    public required string OtpHash { get; set; }

    /// <summary>OTP cifrado con AES-256-GCM para exhibición exclusiva al comprador.</summary>
    public required string OtpCiphertext { get; set; }

    /// <summary>Expiración del código OTP.</summary>
    public DateTimeOffset OtpExpiresAt { get; set; }

    /// <summary>Intentos fallidos acumulados (máximo 5).</summary>
    public short FailedAttempts { get; set; }

    /// <summary>Estado de la cita.</summary>
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    /// <summary>Token de concurrencia optimista mapeado a la columna de sistema `xmin`.</summary>
    public uint Version { get; private set; }

    /// <summary>Pedido asociado.</summary>
    public Order Order { get; set; } = null!;

    /// <summary>Punto de encuentro asociado.</summary>
    public MeetingPoint MeetingPoint { get; set; } = null!;

    /// <summary>Confirma una cita pendiente reservando el bloque horario.</summary>
    public void Confirm()
    {
        if (Status != AppointmentStatus.Pending)
        {
            throw new ConflictException("INVALID_APPOINTMENT_STATE", "Solo se pueden confirmar citas en estado Pending.");
        }

        Status = AppointmentStatus.Confirmed;
    }

    /// <summary>
    /// Valida estado, bloqueo y expiración del OTP. Si el código es incorrecto incrementa <see cref="FailedAttempts"/>
    /// y retorna <c>false</c>; si es válido transiciona a <see cref="AppointmentStatus.Completed"/> y retorna <c>true</c>.
    /// </summary>
    public bool TryCompleteWithOtp(bool otpValid, DateTimeOffset now)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new ConflictException("INVALID_APPOINTMENT_STATE", "La cita debe estar confirmada para validar la entrega.");
        }

        if (FailedAttempts >= 5)
        {
            throw new ForbiddenException("OTP_LOCKED", "La cita fue bloqueada tras superar el máximo de 5 intentos fallidos.");
        }

        if (now > OtpExpiresAt)
        {
            throw new DomainException("OTP_EXPIRED", "El código OTP de la cita ha expirado.");
        }

        if (!otpValid)
        {
            FailedAttempts += 1;
            return false;
        }

        Status = AppointmentStatus.Completed;
        return true;
    }

    /// <summary>Marca inasistencia verificando que el bloque horario haya finalizado.</summary>
    public void MarkNoShow(DateTimeOffset now)
    {
        if (Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
        {
            throw new ConflictException("INVALID_APPOINTMENT_STATE", "No se puede reportar NoShow en el estado actual de la cita.");
        }

        if (now <= EndsAt)
        {
            throw new ValidationDomainException("APPOINTMENT_NOT_ENDED", "Solo puedes reportar inasistencia después de finalizar el bloque horario.");
        }

        Status = AppointmentStatus.NoShow;
    }
}

/// <summary>Registro de penalización por inasistencia (No-Show) o falta operativa.</summary>
public sealed class UserPenalty
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Usuario penalizado.</summary>
    public Guid UserId { get; set; }

    /// <summary>Cita que originó la penalización (si aplica).</summary>
    public Guid? AppointmentId { get; set; }

    /// <summary>Motivo de la penalización.</summary>
    public required string Reason { get; set; }

    /// <summary>Variación de reputación aplicada (ej. -0.50).</summary>
    public decimal ScoreDelta { get; set; }

    /// <summary>Fecha límite de suspensión si se alcanzó el umbral.</summary>
    public DateTimeOffset? BlockedUntil { get; set; }

    /// <summary>Fecha de registro en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario penalizado.</summary>
    public User User { get; set; } = null!;

    /// <summary>Cita relacionada.</summary>
    public Appointment? Appointment { get; set; }
}
