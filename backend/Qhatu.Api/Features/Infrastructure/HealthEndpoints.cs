using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Qhatu.Api.Common;

namespace Qhatu.Api.Features.Infrastructure;

/// <summary>Endpoints de infraestructura para probes de vida (/healthz) y preparación (/readyz).</summary>
public sealed class HealthEndpoints : IEndpoint
{
    /// <summary>Respuesta mínima y segura de estado de salud.</summary>
    public sealed record HealthStatusResponse(string Status);

    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/healthz", LivenessAsync)
            .WithTags("Infrastructure")
            .WithName("GetHealthz")
            .WithSummary("Liveness check en memoria sin I/O externo")
            .AllowAnonymous();

        app.MapGet("/readyz", ReadinessAsync)
            .WithTags("Infrastructure")
            .WithName("GetReadyz")
            .WithSummary("Readiness check contra PostgreSQL Pooler y Redis")
            .AllowAnonymous();
    }

    private static async Task<Ok<HealthStatusResponse>> LivenessAsync(
        HealthCheckService healthChecks,
        CancellationToken ct)
    {
        var report = await healthChecks.CheckHealthAsync(r => r.Tags.Contains("live"), ct);
        return TypedResults.Ok(new HealthStatusResponse(report.Status.ToString()));
    }

    private static async Task<Results<Ok<HealthStatusResponse>, JsonHttpResult<HealthStatusResponse>>> ReadinessAsync(
        HealthCheckService healthChecks,
        CancellationToken ct)
    {
        var report = await healthChecks.CheckHealthAsync(r => r.Tags.Contains("ready"), ct);
        var response = new HealthStatusResponse(report.Status.ToString());

        return report.Status == HealthStatus.Healthy
            ? TypedResults.Ok(response)
            : TypedResults.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
