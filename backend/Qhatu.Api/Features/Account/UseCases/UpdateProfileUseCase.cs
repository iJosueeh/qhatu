using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Features.Auth;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Account.UseCases;

/// <summary>Caso de uso de rectificación de perfil estudiantil (ARCO).</summary>
public interface IUpdateProfileUseCase
{
    /// <summary>Actualiza nombre, carrera y sede predeterminada del estudiante.</summary>
    Task<CurrentUserResponse?> ExecuteAsync(Guid userId, Guid universityId, UpdateProfileRequest request, CancellationToken ct);
}

/// <inheritdoc cref="IUpdateProfileUseCase" />
public sealed class UpdateProfileUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IUpdateProfileUseCase
{
    /// <inheritdoc />
    public Task<CurrentUserResponse?> ExecuteAsync(
        Guid userId,
        Guid universityId,
        UpdateProfileRequest request,
        CancellationToken ct) =>
        txRunner.ExecuteInCurrentTenantAsync<CurrentUserResponse?>(async innerCt =>
        {
            var campusExists = await db.Campuses
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.DefaultCampusId && c.UniversityId == universityId && c.IsActive, innerCt);

            if (!campusExists)
            {
                throw new NotFoundException("CAMPUS_NOT_FOUND", "La sede seleccionada no existe o no está activa.");
            }

            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, innerCt);
            var profile = await db.StudentProfiles.FirstOrDefaultAsync(sp => sp.UserId == userId, innerCt);

            if (user is null || profile is null)
            {
                return null;
            }

            profile.FullName = request.FullName.Trim();
            profile.Career = request.Career.Trim();
            profile.DefaultCampusId = request.DefaultCampusId;

            await db.SaveChangesAsync(innerCt);
            return AuthTokenHelper.ToCurrentUserResponse(user, profile);
        }, ct);
}
