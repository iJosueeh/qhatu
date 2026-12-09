using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.UseCases;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Confirma una imagen subida a Cloudflare R2 tras validar su firma binaria (magic bytes).</summary>
public sealed class ConfirmProductImage : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/products/{id:guid}/images", HandleAsync)
            .WithTags("Products")
            .WithName("ConfirmProductImage")
            .WithSummary("Valida e indexa una imagen subida directamente a Cloudflare R2")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Created<ProductImageResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        ConfirmProductImageRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IConfirmProductImageUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var image = await useCase.ExecuteAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            request,
            ct);

        return TypedResults.Created($"/api/products/{id}", image);
    }
}
