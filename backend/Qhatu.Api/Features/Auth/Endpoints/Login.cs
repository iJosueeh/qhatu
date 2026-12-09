using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;
using Qhatu.Api.Options;

namespace Qhatu.Api.Features.Auth;

/// <summary>Autenticación de estudiante con emisión de JWT y Refresh Token en cookie HttpOnly.</summary>
public sealed class Login : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", HandleAsync)
            .WithTags("Auth")
            .WithName("Login")
            .WithSummary("Inicia sesión y emite Access Token JWT + cookie HttpOnly qhatu_refresh")
            .RequireRateLimiting(RateLimitingExtensions.AuthLogin)
            .AllowAnonymous();

    private static async Task<Results<Ok<AuthSessionResponse>, UnauthorizedHttpResult>> HandleAsync(
        LoginRequest request,
        HttpContext httpContext,
        ILoginUseCase useCase,
        IOptions<JwtOptions> jwtOptions,
        IHostEnvironment env,
        CancellationToken ct)
    {
        var outcome = await useCase.ExecuteAsync(
            request,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        if (!outcome.Succeeded || outcome.Session is null || string.IsNullOrEmpty(outcome.RefreshToken))
        {
            return TypedResults.Unauthorized();
        }

        AuthTokenHelper.SetRefreshCookie(httpContext, outcome.RefreshToken, jwtOptions.Value.RefreshTokenDays, env);
        return TypedResults.Ok(outcome.Session);
    }
}
