using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración de PostgreSQL 17, NpgsqlDataSource, EF Core y RLS multi-tenant.</summary>
public static class DatabaseExtensions
{
    /// <summary>Registra el contexto de tenant, interceptor RLS, NpgsqlDataSource y QhatuDbContext.</summary>
    public static IServiceCollection AddQhatuDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddScoped<TenantDbTransactionInterceptor>();

        services.AddSingleton(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var connectionString = config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:DefaultConnection' es obligatoria.");
            }

            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            return dataSourceBuilder.Build();
        });

        services.AddDbContext<QhatuDbContext>((sp, options) =>
        {
            var dataSource = sp.GetRequiredService<NpgsqlDataSource>();
            var interceptor = sp.GetRequiredService<TenantDbTransactionInterceptor>();

            options.UseNpgsql(dataSource)
                   .UseSnakeCaseNamingConvention()
                   .AddInterceptors(interceptor);
        });

        return services;
    }
}
