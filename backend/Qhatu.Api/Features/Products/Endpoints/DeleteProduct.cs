using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Products.UseCases;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Elimina un producto del vendedor (borrado lógico `Deleted` si tiene órdenes).</summary>
public sealed class DeleteProduct : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/api/products/{id:guid}", HandleAsync)
            .WithTags("Products")
            .WithName("DeleteProduct")
            .WithSummary("Elimina o archiva un producto propio")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IDeleteProductUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        await useCase.ExecuteAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return TypedResults.NoContent();
    }
}
