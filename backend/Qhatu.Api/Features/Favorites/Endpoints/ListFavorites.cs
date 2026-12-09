using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Favorites.Queries;
using Qhatu.Api.Features.Products.Contracts;

namespace Qhatu.Api.Features.Favorites.Endpoints;

/// <summary>Lista los productos guardados en favoritos del estudiante autenticado.</summary>
public sealed class ListFavorites : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/favorites", HandleAsync)
            .WithTags("Favorites")
            .WithName("ListFavorites")
            .WithSummary("Lista los productos favoritos del estudiante")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<PagedResponse<ProductListItemResponse>>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        IFavoriteQueries queries,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(await queries.ListAsync(student.UserId, page, pageSize, ct));
    }
}
