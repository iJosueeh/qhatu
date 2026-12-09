using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.Queries;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Obtiene el detalle público de un producto por su identificador.</summary>
public sealed class GetProductById : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/products/{id:guid}", HandleAsync)
            .WithTags("Products")
            .WithName("GetProductById")
            .WithSummary("Obtiene el detalle de un producto activo")
            .AllowAnonymous();

    private static async Task<Results<Ok<ProductDetailResponse>, NotFound>> HandleAsync(
        Guid id,
        Guid? universityId,
        IProductQueries queries,
        CancellationToken ct)
    {
        var product = await queries.GetByIdAsync(id, universityId, ct);
        return product is not null ? TypedResults.Ok(product) : TypedResults.NotFound();
    }
}
