using Scalar.AspNetCore;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración nativa de OpenAPI v3.1 y Scalar en entornos no productivos.</summary>
public static class OpenApiExtensions
{
    /// <summary>Registra Microsoft.AspNetCore.OpenApi.</summary>
    public static IServiceCollection AddQhatuOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi();
        return services;
    }

    /// <summary>Mapea /openapi/v1.json y Scalar UI únicamente en Development o Staging.</summary>
    public static WebApplication MapQhatuOpenApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        return app;
    }
}
