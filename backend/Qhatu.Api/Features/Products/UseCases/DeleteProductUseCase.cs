using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Products.UseCases;

/// <summary>Caso de uso de eliminación lógica/física de producto.</summary>
public interface IDeleteProductUseCase
{
    /// <summary>Elimina el producto (borrado lógico `Deleted` si tiene pedidos asociados).</summary>
    Task ExecuteAsync(Guid productId, Guid userId, Guid universityId, string? clientIp, CancellationToken ct);
}

/// <inheritdoc cref="IDeleteProductUseCase" />
public sealed class DeleteProductUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    ICatalogCacheService catalogCache,
    IRealtimeNotifier realtimeNotifier,
    ISecurityAuditWriter auditWriter) : IDeleteProductUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        CancellationToken ct)
    {
        var (campusId, categoryId, isForbidden) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var product = await db.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.Status != ProductStatus.Deleted, innerCt)
                ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");

            if (product.SellerId != userId)
            {
                return (Guid.Empty, Guid.Empty, true);
            }

            var targetCampus = product.CampusId;
            var targetCategory = product.CategoryId;

            var hasOrders = await db.OrderItems.AsNoTracking().AnyAsync(oi => oi.ProductId == productId, innerCt);
            if (hasOrders)
            {
                product.Status = ProductStatus.Deleted;
            }
            else
            {
                db.Products.Remove(product);
            }

            await db.SaveChangesAsync(innerCt);
            return (targetCampus, targetCategory, false);
        }, ct);

        if (isForbidden)
        {
            await auditWriter.WriteAsync(
                "AccessDeniedIdor",
                SecurityAuditOutcome.Denied,
                universityId: universityId,
                userId: userId,
                resourceType: "Product",
                resourceId: productId,
                clientIp: clientIp,
                ct: ct);

            throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para eliminar este producto.");
        }

        await catalogCache.InvalidateCampusAsync(universityId, campusId, categoryId, ct);
        await realtimeNotifier.NotifyProductAvailabilityChangedAsync(
            universityId,
            productId,
            ProductStatus.Deleted.ToString(),
            0,
            ct);
    }
}
