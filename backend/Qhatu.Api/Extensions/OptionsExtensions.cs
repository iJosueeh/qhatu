using Qhatu.Api.Options;

namespace Qhatu.Api.Extensions;

/// <summary>Registro y validación temprana de opciones de configuración.</summary>
public static class OptionsExtensions
{
    /// <summary>Registra las opciones fuertemente tipadas con validación al arranque.</summary>
    public static IServiceCollection AddQhatuOptions(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CryptoOptions>()
            .BindConfiguration(CryptoOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<R2Options>()
            .BindConfiguration(R2Options.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisOptions>()
            .BindConfiguration(RedisOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
