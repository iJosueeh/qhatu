using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.Queries;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Lista el catálogo público de productos activos paginado y filtrable.</summary>
public sealed class ListProducts : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/products", HandleAsync)
            .WithTags("Products")
            .WithName("ListProducts")
            .WithSummary("Lista productos activos por sede, categoría o búsqueda textual")
            .AllowAnonymous();

    private static async Task<Ok<PagedResponse<ProductListItemResponse>>> HandleAsync(
        Guid? universityId,
        Guid? campusId,
        Guid? categoryId,
        string? search,
        IProductQueries queries,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default) =>
        TypedResults.Ok(await queries.ListAsync(universityId, campusId, categoryId, search, page, pageSize, ct));
}
