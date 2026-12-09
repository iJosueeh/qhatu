using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Cart.UseCases;

/// <summary>Caso de uso idempotente para eliminar un producto del carrito.</summary>
public interface IRemoveCartItemUseCase
{
    /// <summary>Elimina el ítem del carrito del usuario si existe.</summary>
    Task ExecuteAsync(Guid userId, Guid productId, CancellationToken ct);
}

/// <inheritdoc cref="IRemoveCartItemUseCase" />
public sealed class RemoveCartItemUseCase(QhatuDbContext db) : IRemoveCartItemUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(Guid userId, Guid productId, CancellationToken ct)
    {
        await db.CartItems
            .Where(ci => ci.ProductId == productId && ci.Cart.UserId == userId)
            .ExecuteDeleteAsync(ct);
    }
}
