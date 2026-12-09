using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.SellerAvailabilities.Contracts;
using Qhatu.Api.Features.SellerAvailabilities.Queries;

namespace Qhatu.Api.Features.SellerAvailabilities.Endpoints;

/// <summary>Lista los bloques horarios activos de un vendedor.</summary>
public sealed class GetSellerAvailabilities : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/sellers/{sellerId:guid}/availabilities", HandleAsync)
            .WithTags("SellerAvailabilities")
            .WithName("GetSellerAvailabilities")
            .WithSummary("Lista la disponibilidad horaria activa de un vendedor")
            .AllowAnonymous();

    private static async Task<Ok<IReadOnlyList<SellerAvailabilityResponse>>> HandleAsync(
        Guid sellerId,
        Guid? universityId,
        Guid? campusId,
        ISellerAvailabilityQueries queries,
        CancellationToken ct) =>
        TypedResults.Ok(await queries.ListBySellerAsync(sellerId, universityId, campusId, ct));
}
