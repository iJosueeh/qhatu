using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración de Redis y HealthChecks (/healthz y /readyz).</summary>
public static class HealthChecksExtensions
{
    /// <summary>Registra IConnectionMultiplexer y los checks de liveness y readiness.</summary>
    public static IServiceCollection AddQhatuHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var redisConnection = config["Redis:ConnectionString"]
                ?? throw new InvalidOperationException("La configuración 'Redis:ConnectionString' es obligatoria.");

            var options = ConfigurationOptions.Parse(redisConnection);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 2000;
            options.SyncTimeout = 2000;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddNpgSql(
                sp => sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:DefaultConnection' es obligatoria."),
                healthQuery: "SELECT 1;",
                name: "postgres",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"],
                timeout: TimeSpan.FromSeconds(2))
            .AddRedis(
                sp => sp.GetRequiredService<IConnectionMultiplexer>(),
                name: "redis",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"],
                timeout: TimeSpan.FromSeconds(2));

        return services;
    }
}
