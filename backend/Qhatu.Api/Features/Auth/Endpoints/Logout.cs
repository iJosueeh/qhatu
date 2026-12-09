using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Cierra la sesión actual revocando la familia de Refresh Token en Redis y limpiando la cookie.</summary>
public sealed class Logout : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/logout", HandleAsync)
            .WithTags("Auth")
            .WithName("Logout")
            .WithSummary("Revoca la familia de Refresh Token y limpia la cookie HttpOnly")
            .AllowAnonymous();

    private static async Task<NoContent> HandleAsync(
        HttpContext httpContext,
        ILogoutUseCase useCase,
        IHostEnvironment env,
        CancellationToken ct)
    {
        httpContext.Request.Cookies.TryGetValue(AuthTokenHelper.RefreshCookieName, out var rawToken);
        await useCase.ExecuteAsync(rawToken, ct);
        AuthTokenHelper.ClearRefreshCookie(httpContext, env);
        return TypedResults.NoContent();
    }
}
