using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Cart.Contracts;
using Qhatu.Api.Features.Cart.UseCases;

namespace Qhatu.Api.Features.Cart.Endpoints;

/// <summary>Agrega o actualiza un producto en el carrito sin bloquear stock.</summary>
public sealed class UpsertCartItem : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/api/cart/items/{productId:guid}", HandleAsync)
            .WithTags("Cart")
            .WithName("UpsertCartItem")
            .WithSummary("Agrega o actualiza la cantidad de un producto en el carrito")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<CartResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid productId,
        UpsertCartItemRequest request,
        ClaimsPrincipal principal,
        IUpsertCartItemUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(await useCase.ExecuteAsync(student.UserId, student.UniversityId, productId, request, ct));
    }
}
