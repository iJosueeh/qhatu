using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Orders.Queries;

/// <summary>Consultas de solo lectura para pedidos del estudiante.</summary>
public interface IOrderQueries
{
    /// <summary>Lista los pedidos del usuario filtrados opcionalmente por rol (`buyer`/`seller`) y estado.</summary>
    Task<PagedResponse<OrderSummaryResponse>> ListMyOrdersAsync(
        Guid userId,
        string? role,
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken ct);

    /// <summary>Obtiene el detalle de un pedido validando Anti-IDOR y descifrando OTP solo para el comprador.</summary>
    Task<OrderDetailResponse> GetByIdAsync(
        Guid orderId,
        Guid currentUserId,
        Guid universityId,
        string? clientIp,
        CancellationToken ct);
}

/// <inheritdoc cref="IOrderQueries" />
public sealed class OrderQueries(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IOtpCryptoService otpCrypto,
    ISecurityAuditWriter auditWriter) : IOrderQueries
{
    /// <inheritdoc />
    public Task<PagedResponse<OrderSummaryResponse>> ListMyOrdersAsync(
        Guid userId,
        string? role,
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 50);

        return txRunner.ExecuteInCurrentTenantAsync(async innerCt =>
        {
            var query = db.Orders.AsNoTracking();

            if (string.Equals(role, "buyer", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(o => o.BuyerId == userId);
            }
            else if (string.Equals(role, "seller", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(o => o.SellerId == userId);
            }
            else
            {
                query = query.Where(o => o.BuyerId == userId || o.SellerId == userId);
            }

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var totalCount = await query.CountAsync(innerCt);
            var rawItems = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((normalizedPage - 1) * normalizedSize)
                .Take(normalizedSize)
                .Select(o => new
                {
                    o.Id,
                    o.CampusId,
                    CampusName = o.Campus.Name,
                    o.BuyerId,
                    BuyerName = o.Buyer.StudentProfile!.FullName,
                    o.SellerId,
                    SellerName = o.Seller.StudentProfile!.FullName,
                    o.Total,
                    o.PaymentMethod,
                    o.Status,
                    o.CreatedAt,
                    AppointmentStartsAt = o.Appointment!.StartsAt,
                    AppointmentStatus = o.Appointment.Status
                })
                .ToListAsync(innerCt);

            var items = rawItems.Select(o => new OrderSummaryResponse(
                o.Id,
                o.CampusId,
                o.CampusName,
                o.BuyerId,
                o.BuyerName,
                o.SellerId,
                o.SellerName,
                o.Total.Amount,
                o.PaymentMethod,
                o.Status,
                o.CreatedAt,
                o.AppointmentStartsAt,
                o.AppointmentStatus)).ToList();

            return new PagedResponse<OrderSummaryResponse>(items, normalizedPage, normalizedSize, totalCount);
        }, ct);
    }

    /// <inheritdoc />
    public Task<OrderDetailResponse> GetByIdAsync(
        Guid orderId,
        Guid currentUserId,
        Guid universityId,
        string? clientIp,
        CancellationToken ct) =>
        txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var raw = await db.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => new
                {
                    o.Id,
                    o.UniversityId,
                    o.CampusId,
                    CampusName = o.Campus.Name,
                    o.BuyerId,
                    BuyerName = o.Buyer.StudentProfile!.FullName,
                    o.SellerId,
                    SellerName = o.Seller.StudentProfile!.FullName,
                    o.Total,
                    o.PaymentMethod,
                    o.Status,
                    o.CreatedAt,
                    Items = o.Items.Select(i => new
                    {
                        i.ProductId,
                        ProductTitle = i.Product.Title,
                        i.Quantity,
                        i.UnitPrice
                    }).ToList(),
                    Appointment = o.Appointment == null ? null : new
                    {
                        o.Appointment.Id,
                        o.Appointment.MeetingPointId,
                        MeetingPointName = o.Appointment.MeetingPoint.Name,
                        MeetingPointReference = o.Appointment.MeetingPoint.Reference,
                        o.Appointment.StartsAt,
                        o.Appointment.EndsAt,
                        o.Appointment.Status,
                        o.Appointment.FailedAttempts,
                        o.Appointment.Version,
                        o.Appointment.OtpCiphertext
                    }
                })
                .FirstOrDefaultAsync(innerCt)
                ?? throw new NotFoundException("ORDER_NOT_FOUND", "El pedido solicitado no existe.");

            if (raw.BuyerId != currentUserId && raw.SellerId != currentUserId)
            {
                await auditWriter.WriteAsync(
                    "AccessDeniedIdor",
                    SecurityAuditOutcome.Denied,
                    universityId: universityId,
                    userId: currentUserId,
                    resourceType: "Order",
                    resourceId: orderId,
                    clientIp: clientIp,
                    ct: innerCt);

                throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para ver este pedido.");
            }

            if (raw.Appointment is null)
            {
                throw new NotFoundException("APPOINTMENT_NOT_FOUND", "La cita del pedido no fue encontrada.");
            }

            // El OTP en claro se descifra exclusivamente para el comprador
            var otpCode = raw.BuyerId == currentUserId
                ? otpCrypto.DecryptOtp(raw.Appointment.OtpCiphertext)
                : null;

            return new OrderDetailResponse(
                raw.Id,
                raw.UniversityId,
                raw.CampusId,
                raw.CampusName,
                raw.BuyerId,
                raw.BuyerName,
                raw.SellerId,
                raw.SellerName,
                raw.Total.Amount,
                raw.PaymentMethod,
                raw.Status,
                raw.CreatedAt,
                raw.Items.Select(i => new OrderItemResponse(i.ProductId, i.ProductTitle, i.Quantity, i.UnitPrice.Amount)).ToList(),
                new AppointmentSummaryResponse(
                    raw.Appointment.Id,
                    raw.Appointment.MeetingPointId,
                    raw.Appointment.MeetingPointName,
                    raw.Appointment.MeetingPointReference,
                    raw.Appointment.StartsAt,
                    raw.Appointment.EndsAt,
                    raw.Appointment.Status,
                    raw.Appointment.FailedAttempts,
                    raw.Appointment.Version,
                    otpCode));
        }, ct);
}
