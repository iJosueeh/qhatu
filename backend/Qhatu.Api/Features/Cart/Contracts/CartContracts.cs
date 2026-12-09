using System.ComponentModel.DataAnnotations;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Cart.Contracts;

/// <summary>Solicitud para agregar o actualizar la cantidad de un producto en el carrito.</summary>
public sealed record UpsertCartItemRequest
{
    /// <summary>Cantidad deseada (mínimo 1).</summary>
    [Range(1, 100)]
    public required int Quantity { get; init; }
}

/// <summary>Ítem individual dentro de un grupo vendedor-sede del carrito.</summary>
public sealed record CartItemResponse(
    Guid ProductId,
    string Title,
    int Quantity,
    decimal CurrentPrice,
    int CurrentStock,
    ProductStatus Status,
    bool IsAvailable,
    string? PrimaryImageUrl);

/// <summary>Agrupación single-seller y single-campus lista para checkout.</summary>
public sealed record CartSellerGroupResponse(
    Guid SellerId,
    string SellerName,
    Guid CampusId,
    string CampusName,
    decimal Subtotal,
    IReadOnlyList<CartItemResponse> Items);

/// <summary>Carrito persistente del estudiante (no reserva stock).</summary>
public sealed record CartResponse(
    Guid? CartId,
    int TotalItems,
    IReadOnlyList<CartSellerGroupResponse> Groups);
