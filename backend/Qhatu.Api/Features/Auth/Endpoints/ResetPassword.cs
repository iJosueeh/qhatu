using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Restablece la contraseña y revoca todas las sesiones activas del usuario en Redis.</summary>
public sealed class ResetPassword : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/reset-password", HandleAsync)
            .WithTags("Auth")
            .WithName("ResetPassword")
            .WithSummary("Valida el token de recuperación, actualiza la contraseña y revoca sesiones")
            .AllowAnonymous();

    private static async Task<NoContent> HandleAsync(
        ResetPasswordRequest request,
        IResetPasswordUseCase useCase,
        CancellationToken ct)
    {
        await useCase.ExecuteAsync(request, ct);
        return TypedResults.NoContent();
    }
}
