using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.SellerAvailabilities.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.SellerAvailabilities.UseCases;

/// <summary>Caso de uso para registrar o actualizar un bloque horario de vendedor.</summary>
public interface IUpsertSellerAvailabilityUseCase
{
    /// <summary>Persiste el bloque horario validando `TimeSlot` y anti-solapamiento `23P01`.</summary>
    Task<SellerAvailabilityResponse> ExecuteAsync(
        Guid sellerId,
        Guid universityId,
        UpsertSellerAvailabilityRequest request,
        CancellationToken ct);
}

/// <inheritdoc cref="IUpsertSellerAvailabilityUseCase" />
public sealed class UpsertSellerAvailabilityUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IUpsertSellerAvailabilityUseCase
{
    /// <inheritdoc />
    public Task<SellerAvailabilityResponse> ExecuteAsync(
        Guid sellerId,
        Guid universityId,
        UpsertSellerAvailabilityRequest request,
        CancellationToken ct)
    {
        var slot = new TimeSlot(request.StartTime, request.EndTime);

        return txRunner.ExecuteAsync(universityId, async innerCt =>
        {
            var campusName = await db.Campuses
                .AsNoTracking()
                .Where(c => c.Id == request.CampusId && c.UniversityId == universityId && c.IsActive)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(innerCt)
                ?? throw new NotFoundException("CAMPUS_NOT_FOUND", "La sede seleccionada no existe o no está activa.");

            SellerAvailability entity;
            if (request.Id.HasValue)
            {
                entity = await db.SellerAvailabilities
                    .FirstOrDefaultAsync(sa => sa.Id == request.Id.Value && sa.SellerId == sellerId, innerCt)
                    ?? throw new NotFoundException("AVAILABILITY_NOT_FOUND", "El bloque de disponibilidad no existe.");

                entity.CampusId = request.CampusId;
                entity.DayOfWeek = request.DayOfWeek;
                entity.Slot = slot;
                entity.IsActive = request.IsActive;
            }
            else
            {
                entity = new SellerAvailability
                {
                    UniversityId = universityId,
                    SellerId = sellerId,
                    CampusId = request.CampusId,
                    DayOfWeek = request.DayOfWeek,
                    Slot = slot,
                    IsActive = request.IsActive
                };
                db.SellerAvailabilities.Add(entity);
            }

            await db.SaveChangesAsync(innerCt);

            return new SellerAvailabilityResponse(
                entity.Id,
                entity.SellerId,
                entity.CampusId,
                campusName,
                entity.DayOfWeek,
                entity.Slot.StartTime,
                entity.Slot.EndTime,
                entity.IsActive);
        }, ct);
    }
}
