using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;
using Qhatu.Api.Infrastructure.Storage;

namespace Qhatu.Api.Features.Products.UseCases;

/// <summary>Caso de uso para emitir Presigned URL PUT directa a Cloudflare R2.</summary>
public interface IGetPresignedUploadUrlUseCase
{
    /// <summary>Valida propiedad y límite de 5 imágenes antes de firmar la URL PUT.</summary>
    Task<PresignedUploadResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        PresignedUploadRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IGetPresignedUploadUrlUseCase" />
public sealed class GetPresignedUploadUrlUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IObjectStorage objectStorage,
    ISecurityAuditWriter auditWriter) : IGetPresignedUploadUrlUseCase
{
    /// <summary>Máximo de imágenes permitidas por producto.</summary>
    public const int MaxImagesPerProduct = 5;

    /// <inheritdoc />
    public async Task<PresignedUploadResponse> ExecuteAsync(
        Guid productId,
        Guid userId,
        Guid universityId,
        string? clientIp,
        PresignedUploadRequest request,
        CancellationToken ct)
    {
        if (request.FileSizeBytes <= 0 || request.FileSizeBytes > R2ObjectStorage.MaxFileSizeBytes)
        {
            throw new DomainException("INVALID_IMAGE_SIZE", "El tamaño de imagen debe ser menor o igual a 5 MB.");
        }

        await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var product = await db.Products
                .AsNoTracking()
                .Where(p => p.Id == productId && p.Status != ProductStatus.Deleted)
                .Select(p => new { p.SellerId, ImageCount = p.Images.Count })
                .FirstOrDefaultAsync(innerCt)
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

                throw new ForbiddenException("ACCESS_DENIED", "No tienes permiso para subir imágenes a este producto.");
            }

            if (product.ImageCount >= MaxImagesPerProduct)
            {
                throw new ConflictException("MAX_IMAGES_EXCEEDED", "Un producto puede tener como máximo 5 imágenes.");
            }
        }, ct);

        var presigned = objectStorage.CreatePresignedUploadUrl(universityId, productId, request.ContentType);
        return new PresignedUploadResponse(
            presigned.UploadUrl,
            presigned.R2ObjectKey,
            presigned.PublicUrl,
            presigned.ExpiresAt);
    }
}
