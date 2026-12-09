using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.SellerAvailabilities.Contracts;
using Qhatu.Api.Features.SellerAvailabilities.UseCases;

namespace Qhatu.Api.Features.SellerAvailabilities.Endpoints;

/// <summary>Crea o actualiza un bloque horario de disponibilidad del vendedor.</summary>
public sealed class UpsertSellerAvailability : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/api/seller-availabilities", HandleAsync)
            .WithTags("SellerAvailabilities")
            .WithName("UpsertSellerAvailability")
            .WithSummary("Crea o actualiza un bloque horario de entrega del vendedor")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Ok<SellerAvailabilityResponse>, UnauthorizedHttpResult>> HandleAsync(
        UpsertSellerAvailabilityRequest request,
        ClaimsPrincipal principal,
        IUpsertSellerAvailabilityUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(await useCase.ExecuteAsync(student.UserId, student.UniversityId, request, ct));
    }
}
