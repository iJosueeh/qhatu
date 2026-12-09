using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Features.Account.Queries;

namespace Qhatu.Api.Features.Account;

/// <summary>Exportación de datos personales e historial (Derecho de Acceso y Portabilidad — Ley N.° 29733).</summary>
public sealed class ExportAccountData : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/account/export", HandleAsync)
            .WithTags("Account")
            .WithName("ExportAccountData")
            .WithSummary("Exporta los datos personales e historial del estudiante (ARCO)")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<AccountDataExportResponse>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        IAccountExportQuery query,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var export = await query.ExecuteAsync(student.UserId, ct);
        return export is not null ? TypedResults.Ok(export) : TypedResults.Unauthorized();
    }
}
