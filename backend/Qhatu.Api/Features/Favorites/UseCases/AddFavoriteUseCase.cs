using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Catalog;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Favorites.UseCases;

/// <summary>Caso de uso idempotente para agregar un producto a favoritos.</summary>
public interface IAddFavoriteUseCase
{
    /// <summary>Agrega el producto a favoritos si existe en la universidad del estudiante.</summary>
    Task ExecuteAsync(Guid userId, Guid universityId, Guid productId, CancellationToken ct);
}

/// <inheritdoc cref="IAddFavoriteUseCase" />
public sealed class AddFavoriteUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IAddFavoriteUseCase
{
    /// <inheritdoc />
    public Task ExecuteAsync(Guid userId, Guid universityId, Guid productId, CancellationToken ct) =>
        txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var productExists = await db.Products
                .AsNoTracking()
                .AnyAsync(p => p.Id == productId && p.Status != ProductStatus.Deleted, innerCt);

            if (!productExists)
            {
                throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");
            }

            var alreadySaved = await db.Favorites
                .AsNoTracking()
                .AnyAsync(f => f.UserId == userId && f.ProductId == productId, innerCt);

            if (alreadySaved)
            {
                return;
            }

            db.Favorites.Add(new Favorite
            {
                UserId = userId,
                ProductId = productId,
                UniversityId = universityId,
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(innerCt);
        }, ct);
}
