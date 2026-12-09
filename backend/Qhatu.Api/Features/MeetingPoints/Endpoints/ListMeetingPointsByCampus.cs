using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Api.Features.Universities.Queries;

namespace Qhatu.Api.Features.MeetingPoints;

/// <summary>Lista los puntos de encuentro activos dentro de una sede universitaria.</summary>
public sealed class ListMeetingPointsByCampus : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/campuses/{campusId:guid}/meeting-points", HandleAsync)
            .WithTags("MeetingPoints")
            .WithName("ListMeetingPointsByCampus")
            .WithSummary("Lista los puntos de encuentro activos de una sede")
            .AllowAnonymous();

    private static async Task<Ok<IReadOnlyList<MeetingPointResponse>>> HandleAsync(
        Guid campusId,
        Guid? universityId,
        IMasterQueries queries,
        CancellationToken ct) =>
        TypedResults.Ok(await queries.ListMeetingPointsByCampusAsync(campusId, universityId, ct));
}
