using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;
using Qhatu.Api.Infrastructure.Storage;

namespace Qhatu.Api.Features.Products.UseCases;

/// <summary>Caso de uso de confirmación de imagen subida a Cloudflare R2.</summary>
public interface IConfirmProductImageUseCase
{
    /// <summary>Valida prefijo R2, magic bytes reales en almacenamiento y persiste <see cref="ProductImage"/>.</summary>
    Task<ProductImageResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        ConfirmProductImageRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IConfirmProductImageUseCase" />
public sealed class ConfirmProductImageUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IObjectStorage objectStorage,
    ICatalogCacheService catalogCache,
    ISecurityAuditWriter auditWriter) : IConfirmProductImageUseCase
{
    /// <inheritdoc />
    public async Task<ProductImageResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        ConfirmProductImageRequest request,
        CancellationToken ct)
    {
        var r2Key = new R2ObjectKey(request.R2ObjectKey);
        if (!r2Key.BelongsToProduct(universityId, productId))
        {
            throw new ForbiddenException("INVALID_R2_KEY_SCOPE", "La clave de objeto R2 no corresponde a este producto o universidad.");
        }

        // Validación HeadObject + magic bytes en R2 fuera de la transacción SQL
        await objectStorage.ValidateUploadedImageAsync(r2Key.Value, ct);

        var (image, campusId, categoryId) = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var product = await db.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == productId && p.Status != ProductStatus.Deleted, innerCt)
                ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");

            if (product.SellerId != userId)
            {
                await auditWriter.WriteAsync(
                    "AccessDeniedIdor",
                    SecurityAuditOutcome.Denied,
                    universityId: universityId,
                    userId: userId,
                    resourceType: "Product",
                    resourceId: productId,
                    clientIp: clientIp,
                    ct: innerCt);

                throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para modificar este producto.");
            }

            if (product.Images.Count >= GetPresignedUploadUrlUseCase.MaxImagesPerProduct)
            {
                throw new ConflictException("MAX_IMAGES_EXCEEDED", "El producto ya alcanzó el límite de 5 imágenes.");
            }

            if (request.IsPrimary)
            {
                foreach (var existing in product.Images.Where(i => i.IsPrimary))
                {
                    existing.IsPrimary = false;
                }
            }

            var newImage = new ProductImage
            {
                ProductId = productId,
                R2ObjectKey = r2Key,
                PublicUrl = request.PublicUrl.Trim(),
                IsPrimary = request.IsPrimary,
                SortOrder = request.SortOrder
            };

            db.ProductImages.Add(newImage);
            await db.SaveChangesAsync(innerCt);
            return (newImage, product.CampusId, product.CategoryId);
        }, ct);

        await catalogCache.InvalidateCampusAsync(universityId, campusId, categoryId, ct);

        return new ProductImageResponse(
            image.Id,
            image.R2ObjectKey.Value,
            image.PublicUrl,
            image.IsPrimary,
            image.SortOrder);
    }
}
