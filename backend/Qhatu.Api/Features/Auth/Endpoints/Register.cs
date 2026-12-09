using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Registro de estudiante universitario con validación de dominio institucional y consentimiento Ley 29733.</summary>
public sealed class Register : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/register", HandleAsync)
            .WithTags("Auth")
            .WithName("Register")
            .WithSummary("Registra un nuevo estudiante con correo institucional")
            .RequireRateLimiting(RateLimitingExtensions.AuthRegister)
            .AllowAnonymous();

    private static async Task<Created<RegisterResponse>> HandleAsync(
        RegisterRequest request,
        IRegisterUseCase useCase,
        CancellationToken ct)
    {
        var response = await useCase.ExecuteAsync(request, ct);
        return TypedResults.Created("/api/auth/me", response);
    }
}
