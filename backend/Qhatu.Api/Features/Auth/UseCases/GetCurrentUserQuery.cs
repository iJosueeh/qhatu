using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Consulta de solo lectura para el perfil del estudiante autenticado actual.</summary>
public interface IGetCurrentUserQuery
{
    /// <summary>Obtiene el perfil del usuario autenticado respetando RLS.</summary>
    Task<CurrentUserResponse?> ExecuteAsync(Guid userId, CancellationToken ct);
}

/// <inheritdoc cref="IGetCurrentUserQuery" />
public sealed class GetCurrentUserQuery(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IGetCurrentUserQuery
{
    /// <inheritdoc />
    public Task<CurrentUserResponse?> ExecuteAsync(Guid userId, CancellationToken ct) =>
        txRunner.ExecuteInCurrentTenantAsync<CurrentUserResponse?>(async innerCt =>
        {
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, innerCt);
            var profile = user is null
                ? null
                : await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(sp => sp.UserId == user.Id, innerCt);

            return user is not null && profile is not null
                ? AuthTokenHelper.ToCurrentUserResponse(user, profile)
                : null;
        }, ct);
}
