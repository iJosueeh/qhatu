using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Universities.Queries;

/// <summary>Consultas de solo lectura para catálogos maestros públicos.</summary>
public interface IMasterQueries
{
    /// <summary>Lista las universidades activas.</summary>
    Task<IReadOnlyList<UniversityResponse>> ListUniversitiesAsync(CancellationToken ct);

    /// <summary>Lista las sedes activas de una universidad respetando RLS.</summary>
    Task<IReadOnlyList<CampusResponse>> ListCampusesByUniversityAsync(Guid universityId, CancellationToken ct);

    /// <summary>Lista los puntos de encuentro activos de una sede respetando RLS.</summary>
    Task<IReadOnlyList<MeetingPointResponse>> ListMeetingPointsByCampusAsync(
        Guid campusId,
        Guid? universityId,
        CancellationToken ct);

    /// <summary>Lista las categorías filtradas opcionalmente por tipo.</summary>
    Task<IReadOnlyList<CategoryResponse>> ListCategoriesAsync(CategoryType? type, CancellationToken ct);
}

/// <summary>Implementación CQRS-Lite de <see cref="IMasterQueries"/> con <c>AsNoTracking</c> y proyección directa.</summary>
public sealed class MasterQueries(
    QhatuDbContext db,
    ITenantContext tenantContext,
    ITenantTransactionRunner txRunner) : IMasterQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<UniversityResponse>> ListUniversitiesAsync(CancellationToken ct) =>
        await db.Universities
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .Select(u => new UniversityResponse(u.Id, u.Name, u.Acronym, u.AllowedDomains))
            .ToListAsync(ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<CampusResponse>> ListCampusesByUniversityAsync(
        Guid universityId,
        CancellationToken ct) =>
        txRunner.ExecuteAsync<IReadOnlyList<CampusResponse>>(
            universityId,
            async innerCt => await db.Campuses
                .AsNoTracking()
                .Where(c => c.UniversityId == universityId && c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CampusResponse(c.Id, c.UniversityId, c.Name, c.Address))
                .ToListAsync(innerCt),
            ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MeetingPointResponse>> ListMeetingPointsByCampusAsync(
        Guid campusId,
        Guid? universityId,
        CancellationToken ct)
    {
        var resolvedUniversityId = universityId
            ?? tenantContext.UniversityId
            ?? await db.Universities
                .AsNoTracking()
                .Where(u => u.IsActive)
                .Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(ct);

        if (resolvedUniversityId is null)
        {
            return [];
        }

        return await txRunner.ExecuteAsync<IReadOnlyList<MeetingPointResponse>>(
            resolvedUniversityId.Value,
            async innerCt => await db.MeetingPoints
                .AsNoTracking()
                .Where(mp => mp.CampusId == campusId && mp.IsActive)
                .OrderBy(mp => mp.Name)
                .Select(mp => new MeetingPointResponse(mp.Id, mp.CampusId, mp.Code, mp.Name, mp.Reference))
                .ToListAsync(innerCt),
            ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryResponse>> ListCategoriesAsync(
        CategoryType? type,
        CancellationToken ct)
    {
        var query = db.Categories.AsNoTracking();
        if (type.HasValue)
        {
            query = query.Where(c => c.Type == type.Value);
        }

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Slug, c.Type))
            .ToListAsync(ct);
    }
}
