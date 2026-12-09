using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Email;
using Qhatu.Api.Infrastructure.Security;
using Qhatu.Api.Infrastructure.Storage;

namespace Qhatu.Api.Extensions;

/// <summary>Registro de servicios de infraestructura (Security, Caching, R2 Storage, Email).</summary>
public static class InfrastructureExtensions
{
    /// <summary>Registra los adaptadores de seguridad, Redis, Cloudflare R2 y correo.</summary>
    public static IServiceCollection AddQhatuInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<IJwtProvider, JwtProvider>();
        services.AddSingleton<IOtpCryptoService, OtpCryptoService>();
        services.AddScoped<ISecurityAuditWriter, SecurityAuditWriter>();

        services.AddSingleton<IRefreshTokenStore, RedisRefreshTokenStore>();
        services.AddSingleton<ICatalogCacheService, CatalogCacheService>();
        services.AddSingleton<IObjectStorage, R2ObjectStorage>();

        var emailProvider = configuration["Email:Provider"] ?? "Console";
        if (string.Equals(emailProvider, "Resend", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IEmailSender, ResendEmailSender>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(5);
            });
        }
        else if (string.Equals(emailProvider, "Mailpit", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IEmailSender, MailpitEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, ConsoleEmailSender>();
        }

        return services;
    }
}
