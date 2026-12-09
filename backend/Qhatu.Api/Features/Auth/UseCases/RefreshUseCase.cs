using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de rotación de Refresh Token y detección de reuso.</summary>
public interface IRefreshUseCase
{
    /// <summary>Rota el Refresh Token y revoca la familia si detecta reuso.</summary>
    Task<AuthSessionOutcome> ExecuteAsync(string? rawRefreshToken, string? clientIp, CancellationToken ct);
}

/// <inheritdoc cref="IRefreshUseCase" />
public sealed class RefreshUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IRefreshTokenStore refreshTokenStore,
    IJwtProvider jwtProvider,
    ISecurityAuditWriter auditWriter) : IRefreshUseCase
{
    /// <inheritdoc />
    public async Task<AuthSessionOutcome> ExecuteAsync(string? rawRefreshToken, string? clientIp, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return new(false, false, null, null);
        }

        var result = await refreshTokenStore.RotateAsync(rawRefreshToken, ct);
        if (result.ReuseDetected)
        {
            await auditWriter.WriteAsync(
                "RefreshTokenReuseDetected",
                SecurityAuditOutcome.Blocked,
                universityId: result.UniversityId,
                userId: result.UserId,
                clientIp: clientIp,
                ct: ct);

            return new(false, true, null, null);
        }

        if (!result.IsValid || string.IsNullOrEmpty(result.NewRawToken))
        {
            return new(false, false, null, null);
        }

        var (user, profile) = await txRunner.ExecuteAsync(result.UniversityId, async innerCt =>
        {
            var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == result.UserId && x.IsActive, innerCt);
            var sp = u is null ? null : await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == u.Id, innerCt);
            return (u, sp);
        }, ct);

        if (user is null || profile is null)
        {
            await refreshTokenStore.RevokeByTokenAsync(result.NewRawToken, ct);
            return new(false, false, null, null);
        }

        var (accessToken, expiresAt) = jwtProvider.CreateAccessToken(user.Id, profile.UniversityId, user.EmailVerified, user.Role);
        return new(true, false, new AuthSessionResponse(accessToken, expiresAt, AuthTokenHelper.ToCurrentUserResponse(user, profile)), result.NewRawToken);
    }
}
