using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Cart.UseCases;

namespace Qhatu.Api.Features.Cart.Endpoints;

/// <summary>Elimina un producto del carrito de compras.</summary>
public sealed class RemoveCartItem : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/api/cart/items/{productId:guid}", HandleAsync)
            .WithTags("Cart")
            .WithName("RemoveCartItem")
            .WithSummary("Elimina un producto del carrito")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> HandleAsync(
        Guid productId,
        ClaimsPrincipal principal,
        IRemoveCartItemUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        await useCase.ExecuteAsync(student.UserId, productId, ct);
        return TypedResults.NoContent();
    }
}
