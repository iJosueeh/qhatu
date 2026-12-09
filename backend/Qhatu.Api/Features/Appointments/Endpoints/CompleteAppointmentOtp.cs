using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Features.Appointments.UseCases;

namespace Qhatu.Api.Features.Appointments.Endpoints;

/// <summary>Valida el código OTP/QR en la entrega presencial y completa el pedido.</summary>
public sealed class CompleteAppointmentOtp : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/appointments/{id:guid}/complete", HandleAsync)
            .WithTags("Appointments")
            .WithName("CompleteAppointmentOtp")
            .WithSummary("Valida presencialmente el OTP/QR del comprador para entregar el pedido")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy)
            .RequireRateLimiting(RateLimitingExtensions.OtpComplete);

    private static async Task<Results<Ok<AppointmentResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        CompleteAppointmentOtpRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        ICompleteAppointmentOtpUseCase useCase,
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
