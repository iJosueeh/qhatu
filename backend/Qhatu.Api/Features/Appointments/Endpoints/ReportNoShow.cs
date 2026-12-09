using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Features.Appointments.UseCases;

namespace Qhatu.Api.Features.Appointments.Endpoints;

/// <summary>Reporta inasistencia del comprador tras vencer el bloque horario.</summary>
public sealed class ReportNoShow : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/appointments/{id:guid}/no-show", HandleAsync)
            .WithTags("Appointments")
            .WithName("ReportNoShow")
            .WithSummary("Reporta NoShow tras finalizar la cita, restaura stock y penaliza al comprador")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Ok<AppointmentResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        ReportNoShowRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IReportNoShowUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var response = await useCase.ExecuteAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            request,
            ct);

        return TypedResults.Ok(response);
    }
}
