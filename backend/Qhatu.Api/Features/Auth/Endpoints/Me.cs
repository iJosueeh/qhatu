using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Features.Auth.UseCases;

namespace Qhatu.Api.Features.Auth;

/// <summary>Retorna la información del estudiante autenticado actual.</summary>
public sealed class Me : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/auth/me", HandleAsync)
            .WithTags("Auth")
            .WithName("GetCurrentUser")
            .WithSummary("Obtiene el perfil del estudiante autenticado")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<CurrentUserResponse>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        IGetCurrentUserQuery query,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var user = await query.ExecuteAsync(student.UserId, ct);
        return user is not null ? TypedResults.Ok(user) : TypedResults.Unauthorized();
    }
}
