using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.UseCases;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Actualiza un producto del vendedor verificando concurrencia optimista (`xmin`).</summary>
public sealed class UpdateProduct : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/api/products/{id:guid}", HandleAsync)
            .WithTags("Products")
            .WithName("UpdateProduct")
            .WithSummary("Actualiza un producto propio con control de concurrencia xmin")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Ok<ProductDetailResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        UpdateProductRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IUpdateProductUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var updated = await useCase.ExecuteAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            request,
            ct);

        return TypedResults.Ok(updated);
    }
}
