using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Api.Features.Universities.Queries;

namespace Qhatu.Api.Features.Campuses;

/// <summary>Lista las sedes activas de una universidad respetando RLS.</summary>
public sealed class ListCampusesByUniversity : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/universities/{universityId:guid}/campuses", HandleAsync)
            .WithTags("Campuses")
            .WithName("ListCampusesByUniversity")
            .WithSummary("Lista las sedes activas de una universidad")
            .AllowAnonymous();

    private static async Task<Ok<IReadOnlyList<CampusResponse>>> HandleAsync(
        Guid universityId,
        IMasterQueries queries,
        CancellationToken ct) =>
        TypedResults.Ok(await queries.ListCampusesByUniversityAsync(universityId, ct));
}
