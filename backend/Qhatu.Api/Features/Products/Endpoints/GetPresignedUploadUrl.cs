using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.UseCases;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Genera una Presigned URL PUT hacia Cloudflare R2 para subir una imagen directo desde el cliente.</summary>
public sealed class GetPresignedUploadUrl : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/products/{id:guid}/presigned-upload", HandleAsync)
            .WithTags("Products")
            .WithName("GetPresignedUploadUrl")
            .WithSummary("Genera una URL prefirmada PUT de 5 minutos para Cloudflare R2")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy)
            .RequireRateLimiting(RateLimitingExtensions.PresignedUpload);

    private static async Task<Results<Ok<PresignedUploadResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        PresignedUploadRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IGetPresignedUploadUrlUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            request,
            ct);

        return TypedResults.Ok(result);
    }
}
