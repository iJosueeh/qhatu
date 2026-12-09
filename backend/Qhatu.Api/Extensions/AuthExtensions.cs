using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Qhatu.Api.Options;

namespace Qhatu.Api.Extensions;

/// <summary>Configuración de autenticación JWT Bearer, políticas de autorización y CORS.</summary>
public static class AuthExtensions
{
    /// <summary>Política que exige estudiante autenticado con tenant válido.</summary>
    public const string AuthenticatedStudentPolicy = "AuthenticatedStudent";

    /// <summary>Política que exige además correo institucional verificado.</summary>
    public const string VerifiedStudentPolicy = "VerifiedStudent";

    /// <summary>Política exclusiva para administradores.</summary>
    public const string AdminOnlyPolicy = "AdminOnly";

    /// <summary>Nombre de la política CORS restrictiva.</summary>
    public const string CorsPolicyName = "QhatuCors";

    /// <summary>Registra JWT Bearer (con soporte de rotación por kid), autorización y CORS.</summary>
    public static IServiceCollection AddQhatuAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("La sección 'Jwt' es obligatoria.");

        var signingKeys = jwtOptions.SigningKeys
            .Select(k => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(k.Secret)) { KeyId = k.KeyId })
            .ToArray();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = signingKeys,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthenticatedStudentPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("university_id"))
            .AddPolicy(VerifiedStudentPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("university_id")
                      .RequireClaim("email_verified", "true"))
            .AddPolicy(AdminOnlyPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("role", "Admin"));

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                var origins = environment.IsDevelopment()
                    ? new[] { "http://localhost:3000", "https://qhatu.pe", "https://www.qhatu.pe" }
                    : new[] { "https://qhatu.pe", "https://www.qhatu.pe" };

                policy.WithOrigins(origins)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        return services;
    }
}
