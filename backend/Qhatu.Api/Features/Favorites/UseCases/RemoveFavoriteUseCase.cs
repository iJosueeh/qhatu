using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Favorites.UseCases;

/// <summary>Caso de uso idempotente para quitar un producto de favoritos.</summary>
public interface IRemoveFavoriteUseCase
{
    /// <summary>Elimina el producto de favoritos si existe.</summary>
    Task ExecuteAsync(Guid userId, Guid universityId, Guid productId, CancellationToken ct);
}

/// <inheritdoc cref="IRemoveFavoriteUseCase" />
public sealed class RemoveFavoriteUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IRemoveFavoriteUseCase
{
    /// <inheritdoc />
    public Task ExecuteAsync(Guid userId, Guid universityId, Guid productId, CancellationToken ct) =>
        txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            await db.Favorites
                .Where(f => f.UserId == userId && f.ProductId == productId)
                .ExecuteDeleteAsync(innerCt);
        }, ct);
}
