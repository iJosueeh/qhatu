using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.Queries;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Products.UseCases;

/// <summary>Caso de uso de creación de producto.</summary>
public interface ICreateProductUseCase
{
    /// <summary>Crea una publicación en la sede indicada e invalida el caché de catálogo.</summary>
    Task<ProductDetailResponse> ExecuteAsync(Guid userId, Guid universityId, CreateProductRequest request, CancellationToken ct);
}

/// <inheritdoc cref="ICreateProductUseCase" />
public sealed class CreateProductUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IProductQueries productQueries,
    ICatalogCacheService catalogCache) : ICreateProductUseCase
{
    /// <inheritdoc />
    public async Task<ProductDetailResponse> ExecuteAsync(
        Guid userId,
        Guid universityId,
        CreateProductRequest request,
        CancellationToken ct)
    {
        if (request.Status is not (ProductStatus.Draft or ProductStatus.Active))
        {
            throw new ValidationDomainException("INVALID_INITIAL_STATUS", "Un producto solo puede crearse en estado Draft o Active.");
        }

        var price = Money.Positive(request.Price);
        var effectiveStatus = request.Stock == 0 && request.Status == ProductStatus.Active
            ? ProductStatus.OutOfStock
            : request.Status;

        var productId = await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var categoryExists = await db.Categories.AsNoTracking().AnyAsync(c => c.Id == request.CategoryId, innerCt);
            if (!categoryExists)
            {
                throw new NotFoundException("CATEGORY_NOT_FOUND", "La categoría indicada no existe.");
            }

            var campusExists = await db.Campuses
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.CampusId && c.UniversityId == universityId && c.IsActive, innerCt);
            if (!campusExists)
            {
                throw new NotFoundException("CAMPUS_NOT_FOUND", "La sede indicada no existe o no está activa.");
            }

            var product = new Product
            {
                UniversityId = universityId,
                SellerId = userId,
                CategoryId = request.CategoryId,
                CampusId = request.CampusId,
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Price = price,
                Stock = request.Stock,
                Status = effectiveStatus,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Products.Add(product);
            await db.SaveChangesAsync(innerCt);
            return product.Id;
        }, ct);

        await catalogCache.InvalidateCampusAsync(universityId, request.CampusId, request.CategoryId, ct);

        return await productQueries.GetByIdAsync(productId, universityId, ct)
            ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "No se pudo recuperar el producto creado.");
    }
}
