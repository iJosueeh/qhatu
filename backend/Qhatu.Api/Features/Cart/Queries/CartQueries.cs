using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Cart.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Cart.Queries;

/// <summary>Consultas de solo lectura para el carrito del estudiante.</summary>
public interface ICartQueries
{
    /// <summary>Obtiene el carrito agrupado por (SellerId, CampusId) con disponibilidad vigente.</summary>
    Task<CartResponse> GetAsync(Guid userId, CancellationToken ct);
}

/// <inheritdoc cref="ICartQueries" />
public sealed class CartQueries(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : ICartQueries
{
    /// <inheritdoc />
    public Task<CartResponse> GetAsync(Guid userId, CancellationToken ct) =>
        txRunner.ExecuteInCurrentTenantAsync(async innerCt =>
        {
            var cart = await db.Carts
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => new
                {
                    c.Id,
                    Items = c.Items.Select(ci => new
                    {
                        ci.ProductId,
                        ci.Quantity,
                        ci.Product.Title,
                        ci.Product.Price,
                        ci.Product.Stock,
                        ci.Product.Status,
                        ci.Product.SellerId,
                        SellerName = ci.Product.Seller.StudentProfile!.FullName,
                        ci.Product.CampusId,
                        CampusName = ci.Product.Campus.Name,
                        PrimaryImageUrl = ci.Product.Images.Where(i => i.IsPrimary).Select(i => i.PublicUrl).FirstOrDefault()
                    }).ToList()
                })
                .FirstOrDefaultAsync(innerCt);

            if (cart is null)
            {
                return new CartResponse(null, 0, []);
            }

            var rawItems = cart.Items;

            var groups = rawItems
                .GroupBy(i => new { i.SellerId, i.SellerName, i.CampusId, i.CampusName })
                .Select(g =>
                {
                    var items = g.Select(x => new CartItemResponse(
                        x.ProductId,
                        x.Title,
                        x.Quantity,
                        x.Price.Amount,
                        x.Stock,
                        x.Status,
                        x.Status == ProductStatus.Active && x.Stock >= x.Quantity,
                        x.PrimaryImageUrl)).ToList();

                    var subtotal = items.Where(i => i.IsAvailable).Sum(i => i.CurrentPrice * i.Quantity);
                    return new CartSellerGroupResponse(
                        g.Key.SellerId,
                        g.Key.SellerName,
                        g.Key.CampusId,
                        g.Key.CampusName,
                        subtotal,
                        items);
                })
                .ToList();

            var totalItems = rawItems.Sum(i => i.Quantity);
            return new CartResponse(cart.Id, totalItems, groups);
        }, ct);
}
