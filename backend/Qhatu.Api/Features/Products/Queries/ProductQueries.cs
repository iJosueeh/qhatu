using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Products.Queries;

/// <summary>Consultas de solo lectura para el catálogo público de productos.</summary>
public interface IProductQueries
{
    /// <summary>Lista productos activos con stock paginados y cacheados en Redis cuando no hay búsqueda libre.</summary>
    Task<PagedResponse<ProductListItemResponse>> ListAsync(
        Guid? universityId,
        Guid? campusId,
        Guid? categoryId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct);

    /// <summary>Obtiene el detalle completo de un producto activo o visible.</summary>
    Task<ProductDetailResponse?> GetByIdAsync(Guid productId, Guid? universityId, CancellationToken ct);
}

/// <inheritdoc cref="IProductQueries" />
public sealed class ProductQueries(
    QhatuDbContext db,
    ITenantContext tenantContext,
    ITenantTransactionRunner txRunner,
    ICatalogCacheService catalogCache) : IProductQueries
{
    /// <inheritdoc />
    public async Task<PagedResponse<ProductListItemResponse>> ListAsync(
        Guid? universityId,
        Guid? campusId,
        Guid? categoryId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 50);
        var resolvedUniversityId = await ResolveUniversityIdAsync(universityId, ct);
        if (resolvedUniversityId is null)
        {
            return new([], normalizedPage, normalizedSize, 0);
        }

        var canUseCache = campusId.HasValue && string.IsNullOrWhiteSpace(search) && normalizedPage <= 3;
        if (canUseCache)
        {
            var cached = await catalogCache.GetAsync<PagedResponse<ProductListItemResponse>>(
                resolvedUniversityId.Value,
                campusId!.Value,
                categoryId,
                normalizedPage,
                normalizedSize,
                ct);

            if (cached is not null)
            {
                return cached;
            }
        }

        var result = await txRunner.ExecuteAsync(resolvedUniversityId.Value, async innerCt =>
        {
            var query = db.Products
                .AsNoTracking()
                .Where(p => p.UniversityId == resolvedUniversityId.Value
                    && p.Status == ProductStatus.Active
                    && p.Stock > 0);

            if (campusId.HasValue)
            {
                query = query.Where(p => p.CampusId == campusId.Value);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                query = query.Where(p => EF.Functions.ILike(p.Title, pattern));
            }

            var totalCount = await query.CountAsync(innerCt);
            var rawItems = await query
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip((normalizedPage - 1) * normalizedSize)
                .Take(normalizedSize)
                .Select(p => new
                {
                    p.Id,
                    p.Title,
                    p.Price,
                    p.Stock,
                    p.Status,
                    p.CategoryId,
                    CategoryName = p.Category.Name,
                    p.CampusId,
                    CampusName = p.Campus.Name,
                    p.SellerId,
                    SellerName = p.Seller.StudentProfile!.FullName,
                    SellerReputation = p.Seller.StudentProfile.ReputationScore,
                    PrimaryImageUrl = p.Images.Where(i => i.IsPrimary).Select(i => i.PublicUrl).FirstOrDefault(),
                    p.CreatedAt
                })
                .ToListAsync(innerCt);

            var items = rawItems.Select(p => new ProductListItemResponse(
                p.Id,
                p.Title,
                p.Price.Amount,
                p.Stock,
                p.Status,
                p.CategoryId,
                p.CategoryName,
                p.CampusId,
                p.CampusName,
                p.SellerId,
                p.SellerName,
                p.SellerReputation,
                p.PrimaryImageUrl,
                p.CreatedAt)).ToList();

            return new PagedResponse<ProductListItemResponse>(items, normalizedPage, normalizedSize, totalCount);
        }, ct);

        if (canUseCache)
        {
            await catalogCache.SetAsync(
                resolvedUniversityId.Value,
                campusId!.Value,
                categoryId,
                normalizedPage,
                normalizedSize,
                result,
                ct);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ProductDetailResponse?> GetByIdAsync(Guid productId, Guid? universityId, CancellationToken ct)
    {
        var resolvedUniversityId = await ResolveUniversityIdAsync(universityId, ct);
        if (resolvedUniversityId is null)
        {
            return null;
        }

        return await txRunner.ExecuteAsync<ProductDetailResponse?>(resolvedUniversityId.Value, async innerCt =>
        {
            var raw = await db.Products
                .AsNoTracking()
                .Where(p => p.Id == productId
                    && p.UniversityId == resolvedUniversityId.Value
                    && p.Status != ProductStatus.Deleted)
                .Select(p => new
                {
                    p.Id,
                    p.UniversityId,
                    p.Title,
                    p.Description,
                    p.Price,
                    p.Stock,
                    p.Status,
                    p.CategoryId,
                    CategoryName = p.Category.Name,
                    p.CampusId,
                    CampusName = p.Campus.Name,
                    p.SellerId,
                    SellerName = p.Seller.StudentProfile!.FullName,
                    SellerReputation = p.Seller.StudentProfile.ReputationScore,
                    p.Version,
                    p.CreatedAt,
                    Images = p.Images
                        .OrderBy(i => i.SortOrder)
                        .Select(i => new
                        {
                            i.Id,
                            i.R2ObjectKey,
                            i.PublicUrl,
                            i.IsPrimary,
                            i.SortOrder
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(innerCt);

            return raw is null
                ? null
                : new ProductDetailResponse(
                    raw.Id,
                    raw.UniversityId,
                    raw.Title,
                    raw.Description,
                    raw.Price.Amount,
                    raw.Stock,
                    raw.Status,
                    raw.CategoryId,
                    raw.CategoryName,
                    raw.CampusId,
                    raw.CampusName,
                    raw.SellerId,
                    raw.SellerName,
                    raw.SellerReputation,
                    raw.Version,
                    raw.CreatedAt,
                    raw.Images.Select(i => new ProductImageResponse(
                        i.Id,
                        i.R2ObjectKey.Value,
                        i.PublicUrl,
                        i.IsPrimary,
                        i.SortOrder)).ToList());
        }, ct);
    }

    private async Task<Guid?> ResolveUniversityIdAsync(Guid? explicitUniversityId, CancellationToken ct) =>
        explicitUniversityId
        ?? tenantContext.UniversityId
        ?? await db.Universities
            .AsNoTracking()
            .Where(u => u.IsActive)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(ct);
}
