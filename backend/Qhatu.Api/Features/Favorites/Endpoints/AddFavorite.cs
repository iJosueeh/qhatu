using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Favorites.UseCases;

namespace Qhatu.Api.Features.Favorites.Endpoints;

/// <summary>Guarda un producto en favoritos de forma idempotente.</summary>
public sealed class AddFavorite : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/api/favorites/{productId:guid}", HandleAsync)
            .WithTags("Favorites")
            .WithName("AddFavorite")
            .WithSummary("Agrega un producto a favoritos")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> HandleAsync(
        Guid productId,
        ClaimsPrincipal principal,
        IAddFavoriteUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        await useCase.ExecuteAsync(student.UserId, student.UniversityId, productId, ct);
        return TypedResults.NoContent();
    }
}
