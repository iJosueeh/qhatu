using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Api.Features.Universities.Queries;

namespace Qhatu.Api.Features.Categories;

/// <summary>Lista las categorías del ecosistema mixto de Qhatu.</summary>
public sealed class ListCategories : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/categories", HandleAsync)
            .WithTags("Categories")
            .WithName("ListCategories")
            .WithSummary("Lista las categorías filtrables opcionalmente por tipo")
            .AllowAnonymous();

    private static async Task<Ok<IReadOnlyList<CategoryResponse>>> HandleAsync(
        CategoryType? type,
        IMasterQueries queries,
        CancellationToken ct) =>
        TypedResults.Ok(await queries.ListCategoriesAsync(type, ct));
}
