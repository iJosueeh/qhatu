using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Cart.Contracts;
using Qhatu.Api.Features.Cart.Queries;

namespace Qhatu.Api.Features.Cart.Endpoints;

/// <summary>Obtiene el carrito persistente agrupado por vendedor y sede.</summary>
public sealed class GetCart : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/cart", HandleAsync)
            .WithTags("Cart")
            .WithName("GetCart")
            .WithSummary("Obtiene el carrito del estudiante agrupado por vendedor y sede")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<CartResponse>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        ICartQueries queries,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(await queries.GetAsync(student.UserId, ct));
    }
}
