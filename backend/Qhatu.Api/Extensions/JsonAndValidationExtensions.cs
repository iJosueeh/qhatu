using System.Diagnostics;
using System.Text.Json.Serialization;
using Qhatu.Api.Middleware;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración de System.Text.Json estricto, AddValidation() y RFC 9457 ProblemDetails.</summary>
public static class JsonAndValidationExtensions
{
    /// <summary>Registra validación nativa .NET 10, serialización estricta y manejo global de errores.</summary>
    public static IServiceCollection AddQhatuJsonAndValidation(this IServiceCollection services)
    {
        services.AddValidation();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.SerializerOptions.AllowDuplicateProperties = false;
            options.SerializerOptions.PropertyNameCaseInsensitive = false;
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;

                var traceId = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
                context.ProblemDetails.Extensions.TryAdd("traceId", traceId);

                if (context.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var correlationId)
                    && correlationId is string corrId)
                {
                    context.ProblemDetails.Extensions.TryAdd("correlationId", corrId);
                }
            };
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
