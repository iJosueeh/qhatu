using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;
using Qhatu.Api.Options;

namespace Qhatu.Api.Features.Auth;

/// <summary>Rota el Refresh Token en cookie HttpOnly y detecta reuso para revocar la familia completa.</summary>
public sealed class Refresh : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/refresh", HandleAsync)
            .WithTags("Auth")
            .WithName("RefreshToken")
            .WithSummary("Rota la cookie qhatu_refresh y emite un nuevo Access Token")
            .AllowAnonymous();

    private static async Task<Results<Ok<AuthSessionResponse>, UnauthorizedHttpResult>> HandleAsync(
        HttpContext httpContext,
        IRefreshUseCase useCase,
        IOptions<JwtOptions> jwtOptions,
        IHostEnvironment env,
        CancellationToken ct)
    {
        httpContext.Request.Cookies.TryGetValue(AuthTokenHelper.RefreshCookieName, out var rawToken);

        var outcome = await useCase.ExecuteAsync(
            rawToken,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        if (!outcome.Succeeded || outcome.Session is null || string.IsNullOrEmpty(outcome.RefreshToken))
        {
            AuthTokenHelper.ClearRefreshCookie(httpContext, env);
            return TypedResults.Unauthorized();
        }

        AuthTokenHelper.SetRefreshCookie(httpContext, outcome.RefreshToken, jwtOptions.Value.RefreshTokenDays, env);
        return TypedResults.Ok(outcome.Session);
    }
}
