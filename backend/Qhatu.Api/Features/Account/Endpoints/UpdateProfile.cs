using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Features.Account.UseCases;
using Qhatu.Api.Features.Auth.Contracts;

namespace Qhatu.Api.Features.Account;

/// <summary>Actualiza nombre, carrera y sede predeterminada del estudiante (Rectificación ARCO).</summary>
public sealed class UpdateProfile : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPatch("/api/account/profile", HandleAsync)
            .WithTags("Account")
            .WithName("UpdateProfile")
            .WithSummary("Actualiza el perfil del estudiante autenticado")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<CurrentUserResponse>, UnauthorizedHttpResult>> HandleAsync(
        UpdateProfileRequest request,
        ClaimsPrincipal principal,
        IUpdateProfileUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var updated = await useCase.ExecuteAsync(student.UserId, student.UniversityId, request, ct);
        return updated is not null ? TypedResults.Ok(updated) : TypedResults.Unauthorized();
    }
}
