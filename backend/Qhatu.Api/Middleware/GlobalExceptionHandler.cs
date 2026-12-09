using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Middleware;

/// <summary>Manejador global de excepciones que traduce errores técnicos y de dominio a RFC 9457 ProblemDetails.</summary>
public sealed class GlobalExceptionHandler(
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
        var descriptor = MapException(exception, traceId);

        if (descriptor.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled error {ErrorCode} at {Path}", descriptor.ErrorCode, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Handled domain/data error {ErrorCode} at {Path}", descriptor.ErrorCode, httpContext.Request.Path);
        }

        var detail = descriptor.StatusCode == StatusCodes.Status500InternalServerError && environment.IsDevelopment()
            ? $"{descriptor.Detail} ({exception.GetType().Name}: {exception.GetBaseException().Message})"
            : descriptor.Detail;

        var problem = new ProblemDetails
        {
            Type = descriptor.Type,
            Title = descriptor.Title,
            Status = descriptor.StatusCode,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["errorCode"] = descriptor.ErrorCode;
        problem.Extensions["traceId"] = traceId;

        if (httpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var corr)
            && corr is string correlationId)
        {
            problem.Extensions["correlationId"] = correlationId;
        }

        httpContext.Response.StatusCode = descriptor.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }

    private static ErrorDescriptor MapException(Exception exception, string traceId) => exception switch
    {
        DbUpdateConcurrencyException => new(
            StatusCodes.Status409Conflict,
            "https://qhatu.pe/errors/concurrency-conflict",
            "Conflicto de concurrencia",
            "CONCURRENCY_CONFLICT",
            "El registro fue modificado por otra operación reciente. Actualiza e inténtalo de nuevo."),

        PostgresException pgEx => MapPostgresException(pgEx, traceId),

        ValidationDomainException valEx => new(
            StatusCodes.Status422UnprocessableEntity,
            "https://qhatu.pe/errors/business-rule-violation",
            "Regla de negocio incumplida",
            valEx.ErrorCode,
            valEx.Message),

        ConflictException confEx => new(
            StatusCodes.Status409Conflict,
            "https://qhatu.pe/errors/business-conflict",
            "Conflicto de negocio",
            confEx.ErrorCode,
            confEx.Message),

        ForbiddenException forbEx => new(
            StatusCodes.Status403Forbidden,
            "https://qhatu.pe/errors/forbidden",
            "Acceso denegado",
            forbEx.ErrorCode,
            forbEx.Message),

        NotFoundException notFoundEx => new(
            StatusCodes.Status404NotFound,
            "https://qhatu.pe/errors/not-found",
            "Recurso no encontrado",
            notFoundEx.ErrorCode,
            notFoundEx.Message),

        ExternalServiceException extEx => new(
            StatusCodes.Status502BadGateway,
            "https://qhatu.pe/errors/external-service-error",
            "Servicio externo no disponible",
            extEx.ErrorCode,
            extEx.Message),

        DomainException domEx => new(
            StatusCodes.Status400BadRequest,
            "https://qhatu.pe/errors/domain-error",
            "Error de dominio",
            domEx.ErrorCode,
            domEx.Message),

        _ when FindPostgresException(exception) is { } innerPg => MapPostgresException(innerPg, traceId),

        _ => new(
            StatusCodes.Status500InternalServerError,
            "https://qhatu.pe/errors/internal-error",
            "Error interno del servidor",
            "INTERNAL_SERVER_ERROR",
            $"Ocurrió un error inesperado. Referencia: {traceId}.")
    };

    private static PostgresException? FindPostgresException(Exception exception)
    {
        var current = exception.InnerException;
        while (current is not null)
        {
            if (current is PostgresException pgEx)
            {
                return pgEx;
            }
            current = current.InnerException;
        }

        return null;
    }

    private static ErrorDescriptor MapPostgresException(PostgresException pgEx, string traceId) => pgEx.SqlState switch
    {
        PostgresErrorCodes.ExclusionViolation => pgEx.ConstraintName switch
        {
            "ex_appointments_no_seller_overlap" => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/schedule-conflict",
                "Conflicto de horario",
                "APPOINTMENT_OVERLAP",
                "El vendedor ya tiene una cita confirmada en ese rango horario."),

            "ex_seller_availabilities_no_overlap" => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/availability-conflict",
                "Conflicto de disponibilidad",
                "AVAILABILITY_OVERLAP",
                "El bloque horario se cruza con otra disponibilidad ya registrada."),

            _ => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/schedule-conflict",
                "Conflicto de restricción",
                "EXCLUSION_CONFLICT",
                "La operación entra en conflicto con un registro existente.")
        },

        PostgresErrorCodes.UniqueViolation => pgEx.ConstraintName switch
        {
            "uq_users_institutional_email" => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/duplicate-email",
                "Correo ya registrado",
                "EMAIL_ALREADY_REGISTERED",
                "Ya existe una cuenta registrada con este correo institucional."),

            "uq_student_profiles_univ_code" => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/duplicate-student-code",
                "Código de estudiante ya registrado",
                "STUDENT_CODE_ALREADY_REGISTERED",
                "El código de estudiante ya se encuentra vinculado a otra cuenta."),

            _ => new(
                StatusCodes.Status409Conflict,
                "https://qhatu.pe/errors/duplicate-resource",
                "Recurso duplicado",
                "DUPLICATE_RESOURCE",
                "Ya existe un recurso idéntico registrado.")
        },

        PostgresErrorCodes.QueryCanceled => new(
            StatusCodes.Status504GatewayTimeout,
            "https://qhatu.pe/errors/database-timeout",
            "Tiempo de espera agotado",
            "DATABASE_TIMEOUT",
            "La operación tardó más de lo esperado. Por favor, inténtalo nuevamente."),

        _ => new(
            StatusCodes.Status500InternalServerError,
            "https://qhatu.pe/errors/internal-error",
            "Error interno del servidor",
            "INTERNAL_SERVER_ERROR",
            $"Ocurrió un error inesperado. Referencia: {traceId}.")
    };

    private sealed record ErrorDescriptor(
        int StatusCode,
        string Type,
        string Title,
        string ErrorCode,
        string Detail);
}
