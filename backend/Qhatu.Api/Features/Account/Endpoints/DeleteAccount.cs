using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Features.Account.UseCases;
using Qhatu.Api.Features.Auth;

namespace Qhatu.Api.Features.Account;

/// <summary>Anonimización irreversible de cuenta estudiantil (Cancelación y Oposición — Ley N.° 29733).</summary>
public sealed class DeleteAccount : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/api/account", HandleAsync)
            .WithTags("Account")
            .WithName("DeleteAccount")
            .WithSummary("Anonimiza irreversiblemente la cuenta si no hay órdenes activas (ARCO)")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> HandleAsync(
        [Microsoft.AspNetCore.Mvc.FromBody] DeleteAccountRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IDeleteAccountUseCase useCase,
        IHostEnvironment env,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var deleted = await useCase.ExecuteAsync(
            student.UserId,
            student.UniversityId,
            request.ConfirmPassword,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        if (!deleted)
        {
            return TypedResults.Unauthorized();
        }

        AuthTokenHelper.ClearRefreshCookie(httpContext, env);
        return TypedResults.NoContent();
    }
}
