using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.Queries;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Products.UseCases;

/// <summary>Caso de uso de actualización de producto con concurrencia optimista (`xmin`).</summary>
public interface IUpdateProductUseCase
{
    /// <summary>Actualiza un producto validando propiedad, `xmin` e invalidando caché.</summary>
    Task<ProductDetailResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        UpdateProductRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IUpdateProductUseCase" />
public sealed class UpdateProductUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IProductQueries productQueries,
    ICatalogCacheService catalogCache,
    IRealtimeNotifier realtimeNotifier,
    ISecurityAuditWriter auditWriter) : IUpdateProductUseCase
{
    /// <inheritdoc />
    public async Task<ProductDetailResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        UpdateProductRequest request,
        CancellationToken ct)
    {
        if (request.Status == ProductStatus.Deleted)
        {
            throw new ValidationDomainException("INVALID_PRODUCT_STATUS", "Usa el endpoint DELETE para eliminar un producto.");
        }

        var price = Money.Positive(request.Price);
        var (oldCampusId, oldCategoryId, newStatus, isForbidden) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var product = await db.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.Status != ProductStatus.Deleted, innerCt)
                ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");

            if (product.SellerId != userId)
            {
                return (Guid.Empty, Guid.Empty, ProductStatus.Draft, true);
            }

            var prevCampus = product.CampusId;
            var prevCategory = product.CategoryId;

            db.Entry(product).Property(p => p.Version).OriginalValue = request.Version;

            product.Title = request.Title.Trim();
            product.Description = request.Description.Trim();
            product.Price = price;
            product.Stock = request.Stock;
            product.CategoryId = request.CategoryId;
            product.CampusId = request.CampusId;
            product.Status = request.Stock == 0 && request.Status == ProductStatus.Active
                ? ProductStatus.OutOfStock
                : request.Status;

            await db.SaveChangesAsync(innerCt);
            return (prevCampus, prevCategory, product.Status, false);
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

            throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para modificar este producto.");
        }

        await catalogCache.InvalidateCampusAsync(universityId, oldCampusId, oldCategoryId, ct);
        if (oldCampusId != request.CampusId || oldCategoryId != request.CategoryId)
        {
            await catalogCache.InvalidateCampusAsync(universityId, request.CampusId, request.CategoryId, ct);
        }

        await realtimeNotifier.NotifyProductAvailabilityChangedAsync(
            universityId,
            productId,
            newStatus.ToString(),
            request.Stock,
            ct);

        return await productQueries.GetByIdAsync(productId, universityId, ct)
            ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");
    }
}
