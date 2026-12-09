using Npgsql;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Qhatu.Api.Infrastructure.Observability;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración de Serilog (con redacción PII) y OpenTelemetry ligero (≤ 120 MB RAM).</summary>
public static class ObservabilityExtensions
{
    /// <summary>Registra Serilog y OpenTelemetry Traces/Metrics con exportación OTLP condicional.</summary>
    public static WebApplicationBuilder AddQhatuObservability(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, loggerConfig) =>
        {
            loggerConfig
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
                .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Destructure.With<SensitiveDataDestructuringPolicy>();

            if (context.HostingEnvironment.IsDevelopment())
            {
                loggerConfig.WriteTo.Console();
            }
            else
            {
                loggerConfig.WriteTo.Console(new RenderedCompactJsonFormatter());
            }
        });

        var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        var hasOtlp = !string.IsNullOrWhiteSpace(otlpEndpoint) && Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out _);

        var otelBuilder = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("Qhatu.Api"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.Filter = httpContext =>
                        {
                            var path = httpContext.Request.Path;
                            return !path.StartsWithSegments("/healthz")
                                && !path.StartsWithSegments("/readyz")
                                && !path.StartsWithSegments("/openapi");
                        };
                    })
                    .AddHttpClientInstrumentation()
                    .AddNpgsql();

                if (!builder.Environment.IsDevelopment())
                {
                    tracing.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.10)));
                }

                if (hasOtlp)
                {
                    tracing.AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(otlpEndpoint!);
                        otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
                        otlp.ExportProcessorType = OpenTelemetry.ExportProcessorType.Batch;
                        otlp.BatchExportProcessorOptions = new OpenTelemetry.BatchExportProcessorOptions<System.Diagnostics.Activity>
                        {
                            MaxQueueSize = 512,
                            ScheduledDelayMilliseconds = 5000,
                            MaxExportBatchSize = 128
                        };
                    });
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(QhatuMetrics.MeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddNpgsqlInstrumentation();

                if (hasOtlp)
                {
                    metrics.AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(otlpEndpoint!);
                        otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
                    });
                }
            });

        _ = otelBuilder;
        return builder;
    }
}
