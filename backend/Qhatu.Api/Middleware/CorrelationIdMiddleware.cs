using System.Diagnostics;
using Serilog.Context;

namespace Qhatu.Api.Middleware;

/// <summary>Middleware que propaga o genera X-Correlation-Id y X-Trace-Id en logs y respuestas.</summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    /// <summary>Nombre de la cabecera HTTP de correlación.</summary>
    public const string HeaderName = "X-Correlation-Id";

    /// <summary>Clave en HttpContext.Items para acceder al CorrelationId.</summary>
    public const string ItemKey = "Qhatu.CorrelationId";

    /// <summary>Procesa la petición propagando CorrelationId y TraceId.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName].FirstOrDefault());
        context.Items[ItemKey] = correlationId;

        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            context.Response.Headers["X-Trace-Id"] = traceId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", traceId))
        {
            await next(context);
        }
    }

    private static string ResolveCorrelationId(string? incoming)
    {
        if (!string.IsNullOrWhiteSpace(incoming)
            && incoming.Length <= 64
            && IsSafeAsciiToken(incoming))
        {
            return incoming;
        }

        return Guid.CreateVersion7().ToString("N");
    }

    private static bool IsSafeAsciiToken(string value)
    {
        foreach (var ch in value)
        {
            var isValid = (ch is >= 'a' and <= 'z')
                || (ch is >= 'A' and <= 'Z')
                || (ch is >= '0' and <= '9')
                || ch == '-'
                || ch == '_';
            if (!isValid)
            {
                return false;
            }
        }

        return true;
    }
}
