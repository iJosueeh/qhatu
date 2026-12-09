using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Solicita un token de restablecimiento de contraseña (siempre 202 anti-enumeración).</summary>
public sealed class ForgotPassword : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/forgot-password", HandleAsync)
            .WithTags("Auth")
            .WithName("ForgotPassword")
            .WithSummary("Envía un token de restablecimiento si la cuenta existe (siempre retorna 202)")
            .RequireRateLimiting(RateLimitingExtensions.AuthForgot)
            .AllowAnonymous();

    private static async Task<Accepted> HandleAsync(
        ForgotPasswordRequest request,
        HttpContext httpContext,
        IForgotPasswordUseCase useCase,
        CancellationToken ct)
    {
        await useCase.ExecuteAsync(
            request,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return TypedResults.Accepted((string?)null);
    }
}
