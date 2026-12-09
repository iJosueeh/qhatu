using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Verifica el correo institucional mediante el token enviado al estudiante.</summary>
public sealed class VerifyEmail : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/verify-email", HandleAsync)
            .WithTags("Auth")
            .WithName("VerifyEmail")
            .WithSummary("Confirma el correo institucional usando el token recibido")
            .AllowAnonymous();

    private static async Task<NoContent> HandleAsync(
        VerifyEmailRequest request,
        IVerifyEmailUseCase useCase,
        CancellationToken ct)
    {
        await useCase.ExecuteAsync(request, ct);
        return TypedResults.NoContent();
    }
}
