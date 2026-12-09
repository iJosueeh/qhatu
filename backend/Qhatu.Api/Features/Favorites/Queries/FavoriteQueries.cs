using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Favorites.Queries;

/// <summary>Consultas de solo lectura para productos favoritos del estudiante.</summary>
public interface IFavoriteQueries
{
    /// <summary>Lista los productos guardados en favoritos paginados.</summary>
    Task<PagedResponse<ProductListItemResponse>> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct);
}

/// <inheritdoc cref="IFavoriteQueries" />
public sealed class FavoriteQueries(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IFavoriteQueries
{
    /// <inheritdoc />
    public Task<PagedResponse<ProductListItemResponse>> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 50);

        return txRunner.ExecuteInCurrentTenantAsync(async innerCt =>
        {
            var query = db.Favorites
                .AsNoTracking()
                .Where(f => f.UserId == userId && f.Product.Status != ProductStatus.Deleted);

            var totalCount = await query.CountAsync(innerCt);
            var rawItems = await query
                .OrderByDescending(f => f.CreatedAt)
                .Skip((normalizedPage - 1) * normalizedSize)
                .Take(normalizedSize)
                .Select(f => new
                {
                    f.Product.Id,
                    f.Product.Title,
                    f.Product.Price,
                    f.Product.Stock,
                    f.Product.Status,
                    f.Product.CategoryId,
                    CategoryName = f.Product.Category.Name,
                    f.Product.CampusId,
                    CampusName = f.Product.Campus.Name,
                    f.Product.SellerId,
                    SellerName = f.Product.Seller.StudentProfile!.FullName,
                    SellerReputation = f.Product.Seller.StudentProfile.ReputationScore,
                    PrimaryImageUrl = f.Product.Images.Where(i => i.IsPrimary).Select(i => i.PublicUrl).FirstOrDefault(),
                    f.Product.CreatedAt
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
    }
}
