using Qhatu.Api.Common;
using Qhatu.Api.Common.DomainEvents;
using Qhatu.Api.Extensions;
using Qhatu.Api.Infrastructure.Realtime;
using Qhatu.Api.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddQhatuObservability();

builder.Services
    .AddQhatuOptions()
    .AddQhatuJsonAndValidation()
    .AddQhatuDatabase(builder.Configuration)
    .AddQhatuInfrastructure(builder.Configuration)
    .AddQhatuApplicationServices()
    .AddQhatuAuth(builder.Configuration, builder.Environment)
    .AddQhatuRateLimiting(builder.Configuration)
    .AddQhatuHealthChecks(builder.Configuration)
    .AddQhatuOpenApi()
    .AddScoped<PostCommitDispatcher>()
    .AddSingleton<IRealtimeNotifier, NullRealtimeNotifier>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCors(AuthExtensions.CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapQhatuOpenApi();
app.MapQhatuEndpoints();

app.Run();

/// <summary>Punto de entrada parcial expuesto para pruebas de integración con WebApplicationFactory.</summary>
public partial class Program;
