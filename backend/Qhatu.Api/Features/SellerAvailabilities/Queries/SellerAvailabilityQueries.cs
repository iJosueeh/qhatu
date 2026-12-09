using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Features.SellerAvailabilities.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.SellerAvailabilities.Queries;

/// <summary>Consultas de solo lectura para disponibilidad horaria de vendedores.</summary>
public interface ISellerAvailabilityQueries
{
    /// <summary>Lista los bloques horarios activos de un vendedor, filtrados opcionalmente por sede.</summary>
    Task<IReadOnlyList<SellerAvailabilityResponse>> ListBySellerAsync(
        Guid sellerId,
        Guid? universityId,
        Guid? campusId,
        CancellationToken ct);
}

/// <inheritdoc cref="ISellerAvailabilityQueries" />
public sealed class SellerAvailabilityQueries(
    QhatuDbContext db,
    ITenantContext tenantContext,
    ITenantTransactionRunner txRunner) : ISellerAvailabilityQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<SellerAvailabilityResponse>> ListBySellerAsync(
        Guid sellerId,
        Guid? universityId,
        Guid? campusId,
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

        return await txRunner.ExecuteAsync<IReadOnlyList<SellerAvailabilityResponse>>(
            resolvedUniversityId.Value,
            async innerCt =>
            {
                var query = db.SellerAvailabilities
                    .AsNoTracking()
                    .Where(sa => sa.SellerId == sellerId && sa.IsActive);

                if (campusId.HasValue)
                {
                    query = query.Where(sa => sa.CampusId == campusId.Value);
                }

                return await query
                    .OrderBy(sa => sa.DayOfWeek)
                    .ThenBy(sa => sa.Slot.StartTime)
                    .Select(sa => new SellerAvailabilityResponse(
                        sa.Id,
                        sa.SellerId,
                        sa.CampusId,
                        sa.Campus.Name,
                        sa.DayOfWeek,
                        sa.Slot.StartTime,
                        sa.Slot.EndTime,
                        sa.IsActive))
                    .ToListAsync(innerCt);
            }, ct);
    }
}
