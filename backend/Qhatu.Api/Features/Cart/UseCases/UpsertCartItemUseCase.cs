using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Cart.Contracts;
using Qhatu.Api.Features.Cart.Queries;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Cart.UseCases;

/// <summary>Caso de uso para agregar o actualizar la cantidad de un ítem en el carrito.</summary>
public interface IUpsertCartItemUseCase
{
    /// <summary>Valida disponibilidad sin bloquear stock y actualiza el carrito del estudiante.</summary>
    Task<CartResponse> ExecuteAsync(
        Guid userId,
        Guid universityId,
        Guid productId,
        UpsertCartItemRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IUpsertCartItemUseCase" />
public sealed class UpsertCartItemUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    ICartQueries cartQueries) : IUpsertCartItemUseCase
{
    /// <inheritdoc />
    public async Task<CartResponse> ExecuteAsync(
        Guid userId,
        Guid universityId,
        Guid productId,
        UpsertCartItemRequest request,
        CancellationToken ct)
    {
        await txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var product = await db.Products
                .AsNoTracking()
                .Where(p => p.Id == productId && p.Status != ProductStatus.Deleted)
                .Select(p => new { p.SellerId, p.Status, p.Stock })
                .FirstOrDefaultAsync(innerCt)
                ?? throw new NotFoundException("PRODUCT_NOT_FOUND", "El producto solicitado no existe.");

            if (product.SellerId == userId)
            {
                throw new ValidationDomainException("SELF_PURCHASE_NOT_ALLOWED", "No puedes agregar tus propios productos al carrito.");
            }

            if (product.Status != ProductStatus.Active || product.Stock < request.Quantity)
            {
                throw new ConflictException("INSUFFICIENT_STOCK", "No hay stock suficiente disponible para este producto.");
            }

            var cart = await db.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == userId, innerCt);

            if (cart is null)
            {
                cart = new Domain.Entities.Ordering.Cart
                {
                    UserId = userId,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                db.Carts.Add(cart);
            }
            else
            {
                cart.UpdatedAt = DateTimeOffset.UtcNow;
            }

            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (existingItem is null)
            {
                db.CartItems.Add(new CartItem
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = request.Quantity
                });
            }
            else
            {
                existingItem.Quantity = request.Quantity;
            }

            await db.SaveChangesAsync(innerCt);
        }, ct);

        return await cartQueries.GetAsync(userId, ct);
    }
}
