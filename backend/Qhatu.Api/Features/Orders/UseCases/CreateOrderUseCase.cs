using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Orders.Queries;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Observability;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Orders.UseCases;

/// <summary>Caso de uso transaccional de checkout single-seller con descuento atómico de stock y cita 1:1.</summary>
public interface ICreateOrderUseCase
{
    /// <summary>Confirma el pedido desde el carrito, descuenta stock atómicamente y crea la cita con OTP.</summary>
    Task<OrderDetailResponse> ExecuteAsync(
        Guid buyerId,
        Guid universityId,
        string? clientIp,
        CreateOrderRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="ICreateOrderUseCase" />
public sealed class CreateOrderUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IProductStockStore stockStore,
    IOtpCryptoService otpCrypto,
    IOrderQueries orderQueries,
    ICatalogCacheService catalogCache,
    IRealtimeNotifier realtimeNotifier) : ICreateOrderUseCase
{
    private static readonly TimeZoneInfo LimaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");

    /// <inheritdoc />
    public async Task<OrderDetailResponse> ExecuteAsync(
        Guid buyerId,
        Guid universityId,
        string? clientIp,
        CreateOrderRequest request,
        CancellationToken ct)
    {
        if (buyerId == request.SellerId)
        {
            throw new ValidationDomainException("SELF_PURCHASE_NOT_ALLOWED", "No puedes comprarte a ti mismo.");
        }

        if (request.PaymentMethod == PaymentMethod.Card)
        {
            throw new ValidationDomainException("PAYMENT_METHOD_NOT_SUPPORTED_IN_MVP", "El pago con tarjeta estará disponible en Fase 2.");
        }

        if (request.EndsAt <= request.StartsAt)
        {
            throw new ValidationDomainException("INVALID_APPOINTMENT_RANGE", "La hora de fin debe ser posterior al inicio.");
        }

        var limaStart = TimeZoneInfo.ConvertTime(request.StartsAt, LimaTimeZone);
        var limaEnd = TimeZoneInfo.ConvertTime(request.EndsAt, LimaTimeZone);
        if (limaStart.Date != limaEnd.Date)
        {
            throw new ValidationDomainException("APPOINTMENT_CROSSES_MIDNIGHT", "La cita debe iniciar y terminar el mismo día en horario de Lima.");
        }

        var isoDayOfWeek = limaStart.DayOfWeek == DayOfWeek.Sunday ? (short)7 : (short)limaStart.DayOfWeek;
        var localStart = TimeOnly.FromDateTime(limaStart.DateTime);
        var localEnd = TimeOnly.FromDateTime(limaEnd.DateTime);
        var now = DateTimeOffset.UtcNow;

        Guid orderId;
        IReadOnlyList<DecrementedProductResult> decremented;

        try
        {
            (orderId, decremented) = await txRunner.ExecuteAsync(universityId, async innerCt =>
            {
                var buyerProfile = await db.StudentProfiles
                    .AsNoTracking()
                    .Where(sp => sp.UserId == buyerId)
                    .Select(sp => new { sp.BlockedUntil, sp.User.EmailVerified })
                    .FirstOrDefaultAsync(innerCt)
                    ?? throw new NotFoundException("BUYER_NOT_FOUND", "No se encontró el perfil del comprador.");

                if (!buyerProfile.EmailVerified)
                {
                    throw new ForbiddenException("EMAIL_NOT_VERIFIED", "Debes verificar tu correo institucional antes de realizar pedidos.");
                }

                if (buyerProfile.BlockedUntil.HasValue && buyerProfile.BlockedUntil.Value > now)
                {
                    throw new ForbiddenException(
                        "BUYER_SUSPENDED",
                        "Tu cuenta está temporalmente suspendida para reservar citas contraentrega por inasistencias previas.");
                }

                var meetingPointExists = await db.MeetingPoints
                    .AsNoTracking()
                    .AnyAsync(mp => mp.Id == request.MeetingPointId && mp.CampusId == request.CampusId && mp.IsActive, innerCt);

                if (!meetingPointExists)
                {
                    throw new NotFoundException("MEETING_POINT_NOT_FOUND", "El punto de encuentro seleccionado no existe o no está activo.");
                }

                var sellerAvailable = await db.SellerAvailabilities
                    .AsNoTracking()
                    .AnyAsync(sa =>
                        sa.SellerId == request.SellerId
                        && sa.CampusId == request.CampusId
                        && sa.DayOfWeek == isoDayOfWeek
                        && sa.IsActive
                        && sa.Slot.StartTime <= localStart
                        && sa.Slot.EndTime >= localEnd, innerCt);

                if (!sellerAvailable)
                {
                    throw new ValidationDomainException(
                        "SELLER_NOT_AVAILABLE",
                        "El vendedor no tiene disponibilidad activa en ese rango horario para la sede seleccionada.");
                }

                var cartItems = await db.CartItems
                    .AsNoTracking()
                    .Where(ci => ci.Cart.UserId == buyerId
                        && ci.Product.SellerId == request.SellerId
                        && ci.Product.CampusId == request.CampusId)
                    .Select(ci => new { ci.Id, ci.ProductId, ci.Quantity })
                    .ToListAsync(innerCt);

                if (cartItems.Count == 0)
                {
                    throw new ValidationDomainException(
                        "EMPTY_CART_FOR_SELLER",
                        "No tienes productos de este vendedor y sede en tu carrito.");
                }

                var stockUpdates = await stockStore.TryDecrementStockAsync(
                    universityId,
                    cartItems.Select(i => (i.ProductId, i.Quantity)).ToList(),
                    innerCt);

                var total = new Money(stockUpdates.Sum(i => i.UnitPrice.Amount * i.Quantity));

                var order = new Order
                {
                    UniversityId = universityId,
                    CampusId = request.CampusId,
                    BuyerId = buyerId,
                    SellerId = request.SellerId,
                    Total = total,
                    PaymentMethod = request.PaymentMethod,
                    Status = OrderStatus.PendingAppointment,
                    CreatedAt = now
                };

                foreach (var item in stockUpdates)
                {
                    order.Items.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    });
                }

                order.StatusHistory.Add(new OrderStatusHistory
                {
                    UniversityId = universityId,
                    OrderId = order.Id,
                    PreviousStatus = null,
                    NewStatus = OrderStatus.PendingAppointment,
                    ActorId = buyerId,
                    CreatedAt = now
                });

                var appointmentId = Guid.CreateVersion7();
                var rawOtp = otpCrypto.GenerateOtpCode();
                var appointment = new Appointment
                {
                    Id = appointmentId,
                    OrderId = order.Id,
                    UniversityId = universityId,
                    SellerId = request.SellerId,
                    CampusId = request.CampusId,
                    MeetingPointId = request.MeetingPointId,
                    StartsAt = request.StartsAt.ToUniversalTime(),
                    EndsAt = request.EndsAt.ToUniversalTime(),
                    OtpHash = otpCrypto.HashOtp(rawOtp, appointmentId),
                    OtpCiphertext = otpCrypto.EncryptOtp(rawOtp),
                    OtpExpiresAt = request.EndsAt.ToUniversalTime().AddMinutes(30),
                    FailedAttempts = 0,
                    Status = AppointmentStatus.Pending
                };

                db.Orders.Add(order);
                db.Appointments.Add(appointment);

                var cartItemIds = cartItems.Select(ci => ci.Id).ToList();
                await db.CartItems.Where(ci => cartItemIds.Contains(ci.Id)).ExecuteDeleteAsync(innerCt);

                await db.SaveChangesAsync(innerCt);
                return (order.Id, stockUpdates);
            }, ct);
        }
        catch (ConflictException ex) when (ex.ErrorCode == "INSUFFICIENT_STOCK")
        {
            QhatuMetrics.StockConflicts.Add(1);
            throw;
        }

        // Efectos post-commit fuera de la transacción SQL
        QhatuMetrics.OrdersCreated.Add(1);
        var outOfStockItems = decremented.Where(d => d.RemainingStock == 0).ToList();
        foreach (var categoryId in outOfStockItems.Select(i => i.CategoryId).Distinct())
        {
            await catalogCache.InvalidateCampusAsync(universityId, request.CampusId, categoryId, ct);
        }

        await realtimeNotifier.NotifyOrderCreatedAsync(universityId, request.SellerId, orderId, now, ct);
        foreach (var item in outOfStockItems)
        {
            await realtimeNotifier.NotifyProductAvailabilityChangedAsync(
                universityId,
                item.ProductId,
                ProductStatus.OutOfStock.ToString(),
                0,
                ct);
        }

        return await orderQueries.GetByIdAsync(orderId, buyerId, universityId, clientIp, ct);
    }
}
