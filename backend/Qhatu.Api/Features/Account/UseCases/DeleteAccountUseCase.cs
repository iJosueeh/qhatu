using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Account.UseCases;

/// <summary>Caso de uso de anonimización irreversible de cuenta (Ley N.° 29733).</summary>
public interface IDeleteAccountUseCase
{
    /// <summary>Anonimiza la cuenta si no tiene órdenes activas y revoca sesiones en Redis.</summary>
    Task<bool> ExecuteAsync(Guid userId, Guid universityId, string confirmPassword, string? clientIp, CancellationToken ct);
}

/// <inheritdoc cref="IDeleteAccountUseCase" />
public sealed class DeleteAccountUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IPasswordHasher passwordHasher,
    IRefreshTokenStore refreshTokenStore,
    ISecurityAuditWriter auditWriter) : IDeleteAccountUseCase
{
    /// <inheritdoc />
    public async Task<bool> ExecuteAsync(
        Guid userId,
        Guid universityId,
        string confirmPassword,
        string? clientIp,
        CancellationToken ct)
    {
        var deleted = await txRunner.ExecuteInCurrentTenantAsync(async innerCt =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, innerCt);
            var profile = user is null
                ? null
                : await db.StudentProfiles.FirstOrDefaultAsync(sp => sp.UserId == user.Id, innerCt);

            if (user is null || profile is null)
            {
                return false;
            }

            if (!await passwordHasher.VerifyAsync(confirmPassword, user.PasswordHash, innerCt))
            {
                throw new DomainException("INVALID_PASSWORD", "La contraseña ingresada es incorrecta.");
            }

            var hasActiveOrders = await db.Orders
                .AsNoTracking()
                .AnyAsync(o =>
                    (o.BuyerId == user.Id || o.SellerId == user.Id)
                    && (o.Status == OrderStatus.PendingAppointment || o.Status == OrderStatus.Confirmed), innerCt);

            if (hasActiveOrders)
            {
                throw new ConflictException(
                    "ACTIVE_ORDERS_EXIST",
                    "No puedes eliminar tu cuenta mientras tengas órdenes activas o citas confirmadas pendientes.");
            }

            user.InstitutionalEmail = new InstitutionalEmail($"deleted_{user.Id}@anonymized.qhatu.local");
            user.PasswordHash = "ANONYMIZED";
            user.IsActive = false;
            user.EmailVerified = false;
            user.AnonymizedAt = DateTimeOffset.UtcNow;

            profile.StudentCode = new StudentCode($"DEL-{user.Id.ToString("N")[..8]}");
            profile.FullName = "Usuario Eliminado";
            profile.Career = "N/A";

            await db.VerificationTokens.Where(t => t.UserId == user.Id).ExecuteDeleteAsync(innerCt);
            await db.Favorites.Where(f => f.UserId == user.Id).ExecuteDeleteAsync(innerCt);
            await db.Carts.Where(c => c.UserId == user.Id).ExecuteDeleteAsync(innerCt);

            await db.SaveChangesAsync(innerCt);
            return true;
        }, ct);

        if (!deleted)
        {
            return false;
        }

        await refreshTokenStore.RevokeAllForUserAsync(userId, ct);
        await auditWriter.WriteAsync(
            "AccountAnonymized",
            SecurityAuditOutcome.Success,
            universityId: universityId,
            userId: userId,
            clientIp: clientIp,
            ct: ct);

        return true;
    }
}
