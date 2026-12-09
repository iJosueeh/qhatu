using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Qhatu.Api.Middleware;

namespace Qhatu.Api.Extensions;

/// <summary>Políticas de Rate Limiting para Auth, R2, OTP y Creación de Pedidos.</summary>
public static class RateLimitingExtensions
{
    /// <summary>Política para login (5 req/min por IP).</summary>
    public const string AuthLogin = "AuthLogin";

    /// <summary>Política para registro (3 req/5 min por IP).</summary>
    public const string AuthRegister = "AuthRegister";

    /// <summary>Política para recuperación de contraseña (3 req/15 min por IP).</summary>
    public const string AuthForgot = "AuthForgot";

    /// <summary>Política para generación de Presigned URLs (10 req/min por UserId).</summary>
    public const string PresignedUpload = "PresignedUpload";

    /// <summary>Política para validación presencial OTP (5 req/5 min por UserId+AppointmentId).</summary>
    public const string OtpComplete = "OtpComplete";

    /// <summary>Política para creación de órdenes (5 req/min por UserId).</summary>
    public const string OrderCreate = "OrderCreate";

    /// <summary>Registra las políticas de rate limiting con respuestas RFC 9457.</summary>
    public static IServiceCollection AddQhatuRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IConfiguration>((options, config) =>
            {
                var multiplier = Math.Max(1, config.GetValue<int?>("RateLimiting:PermitMultiplier") ?? 1);
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, ct) =>
            {
                var retryAfterSeconds = 60;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                }

                context.HttpContext.Response.Headers.RetryAfter =
                    retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

                var problem = new ProblemDetails
                {
                    Type = "https://qhatu.pe/errors/rate-limit-exceeded",
                    Title = "Demasiadas solicitudes",
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = "Has superado el límite de solicitudes permitido. Inténtalo nuevamente en unos momentos.",
                    Instance = context.HttpContext.Request.Path
                };
                problem.Extensions["errorCode"] = "RATE_LIMIT_EXCEEDED";
                problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

                if (context.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var corr)
                    && corr is string correlationId)
                {
                    problem.Extensions["correlationId"] = correlationId;
                }

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(problem, ct);
            };

            options.AddPolicy(AuthLogin, httpContext =>
                FixedWindowPartition(GetClientIp(httpContext), permitLimit: 5 * multiplier, TimeSpan.FromMinutes(1)));

            options.AddPolicy(AuthRegister, httpContext =>
                FixedWindowPartition(GetClientIp(httpContext), permitLimit: 3 * multiplier, TimeSpan.FromMinutes(5)));

            options.AddPolicy(AuthForgot, httpContext =>
                FixedWindowPartition(GetClientIp(httpContext), permitLimit: 3 * multiplier, TimeSpan.FromMinutes(15)));

            options.AddPolicy(PresignedUpload, httpContext =>
                FixedWindowPartition(GetUserOrIp(httpContext), permitLimit: 10 * multiplier, TimeSpan.FromMinutes(1)));

            options.AddPolicy(OtpComplete, httpContext =>
            {
                var appointmentId = httpContext.Request.RouteValues["id"]?.ToString() ?? "unknown";
                var key = $"{GetUserOrIp(httpContext)}:{appointmentId}";
                return FixedWindowPartition(key, permitLimit: 5 * multiplier, TimeSpan.FromMinutes(5));
            });

            options.AddPolicy(OrderCreate, httpContext =>
                FixedWindowPartition(GetUserOrIp(httpContext), permitLimit: 5 * multiplier, TimeSpan.FromMinutes(1)));
            });

        return services;
    }

    private static RateLimitPartition<string> FixedWindowPartition(string partitionKey, int permitLimit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0,
                AutoReplenishment = true
            });

    private static string GetClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";

    private static string GetUserOrIp(HttpContext context) =>
        context.User.FindFirstValue("sub") ?? GetClientIp(context);
}
