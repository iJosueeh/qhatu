using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.Products.UseCases;

namespace Qhatu.Api.Features.Products.Endpoints;

/// <summary>Publica un nuevo producto en el campus del estudiante verificado.</summary>
public sealed class CreateProduct : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/products", HandleAsync)
            .WithTags("Products")
            .WithName("CreateProduct")
            .WithSummary("Crea un producto (requiere correo institucional verificado)")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Created<ProductDetailResponse>, UnauthorizedHttpResult>> HandleAsync(
        CreateProductRequest request,
        ClaimsPrincipal principal,
        ICreateProductUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var created = await useCase.ExecuteAsync(student.UserId, student.UniversityId, request, ct);
        return TypedResults.Created($"/api/products/{created.Id}", created);
    }
}
