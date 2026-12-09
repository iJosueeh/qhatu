using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Features.Appointments.UseCases;

namespace Qhatu.Api.Features.Appointments.Endpoints;

/// <summary>Confirma una cita presencial pendiente por parte del vendedor.</summary>
public sealed class ConfirmAppointment : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/appointments/{id:guid}/confirm", HandleAsync)
            .WithTags("Appointments")
            .WithName("ConfirmAppointment")
            .WithSummary("Confirma una cita pendiente verificando disponibilidad sin solapamiento")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy);

    private static async Task<Results<Ok<AppointmentResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        ConfirmAppointmentRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IConfirmAppointmentUseCase useCase,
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
