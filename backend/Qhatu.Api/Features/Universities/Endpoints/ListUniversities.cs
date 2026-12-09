using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Api.Features.Universities.Queries;

namespace Qhatu.Api.Features.Universities;

/// <summary>Lista las universidades activas en la plataforma.</summary>
public sealed class ListUniversities : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/universities", HandleAsync)
            .WithTags("Universities")
            .WithName("ListUniversities")
            .WithSummary("Lista las universidades activas (UTP en Fase 1)")
            .AllowAnonymous();

    private static async Task<Ok<IReadOnlyList<UniversityResponse>>> HandleAsync(
        IMasterQueries queries,
        CancellationToken ct) =>
        TypedResults.Ok(await queries.ListUniversitiesAsync(ct));
}
