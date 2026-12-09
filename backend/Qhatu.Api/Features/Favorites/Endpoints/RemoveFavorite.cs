using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Favorites.UseCases;

namespace Qhatu.Api.Features.Favorites.Endpoints;

/// <summary>Elimina un producto de favoritos de forma idempotente.</summary>
public sealed class RemoveFavorite : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/api/favorites/{productId:guid}", HandleAsync)
            .WithTags("Favorites")
            .WithName("RemoveFavorite")
            .WithSummary("Quita un producto de favoritos")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> HandleAsync(
        Guid productId,
        ClaimsPrincipal principal,
        IRemoveFavoriteUseCase useCase,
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
