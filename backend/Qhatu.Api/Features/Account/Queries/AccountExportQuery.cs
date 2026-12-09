using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Account.Queries;

/// <summary>Consulta de exportación de datos personales e historial (ARCO).</summary>
public interface IAccountExportQuery
{
    /// <summary>Exporta datos personales, órdenes y penalizaciones del estudiante.</summary>
    Task<AccountDataExportResponse?> ExecuteAsync(Guid userId, CancellationToken ct);
}

/// <inheritdoc cref="IAccountExportQuery" />
public sealed class AccountExportQuery(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner) : IAccountExportQuery
{
    /// <inheritdoc />
    public Task<AccountDataExportResponse?> ExecuteAsync(Guid userId, CancellationToken ct) =>
        txRunner.ExecuteInCurrentTenantAsync(async innerCt =>
        {
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, innerCt);
            var profile = user is null
                ? null
                : await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(sp => sp.UserId == user.Id, innerCt);

            if (user is null || profile is null)
            {
                return null;
            }

            var orders = await db.Orders
                .AsNoTracking()
                .Where(o => o.BuyerId == user.Id || o.SellerId == user.Id)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new ExportedOrderSummary(o.Id, o.Status, o.PaymentMethod, o.Total.Amount, o.CreatedAt))
                .ToListAsync(innerCt);

            var penalties = await db.UserPenalties
                .AsNoTracking()
                .Where(p => p.UserId == user.Id)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new ExportedPenaltySummary(p.Id, p.Reason, p.ScoreDelta, p.BlockedUntil, p.CreatedAt))
                .ToListAsync(innerCt);

            return new AccountDataExportResponse(
                user.Id,
                profile.UniversityId,
                user.InstitutionalEmail.Value,
                user.EmailVerified,
                profile.StudentCode.Value,
                profile.FullName,
                profile.Career,
                profile.DefaultCampusId,
                profile.ReputationScore,
                profile.MissedAppointments,
                user.PrivacyAcceptedAt,
                user.TermsVersion,
                user.CreatedAt,
                orders,
                penalties);
        }, ct);
}
