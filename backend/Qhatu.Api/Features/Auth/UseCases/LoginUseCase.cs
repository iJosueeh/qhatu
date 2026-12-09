using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Resultado de autenticación o rotación de sesión.</summary>
public sealed record AuthSessionOutcome(
    bool Succeeded,
    bool ReuseDetected,
    AuthSessionResponse? Session,
    string? RefreshToken);

/// <summary>Caso de uso de inicio de sesión con credenciales institucionales.</summary>
public interface ILoginUseCase
{
    /// <summary>Autentica al estudiante y emite JWT + Refresh Token.</summary>
    Task<AuthSessionOutcome> ExecuteAsync(LoginRequest request, string? clientIp, CancellationToken ct);
}

/// <inheritdoc cref="ILoginUseCase" />
public sealed class LoginUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IPasswordHasher passwordHasher,
    IJwtProvider jwtProvider,
    IRefreshTokenStore refreshTokenStore,
    ISecurityAuditWriter auditWriter) : ILoginUseCase
{
    /// <inheritdoc />
    public async Task<AuthSessionOutcome> ExecuteAsync(LoginRequest request, string? clientIp, CancellationToken ct)
    {
        var email = new InstitutionalEmail(request.InstitutionalEmail);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.InstitutionalEmail == email, ct);

        if (user is null || !user.IsActive || !await passwordHasher.VerifyAsync(request.Password, user.PasswordHash, ct))
        {
            await auditWriter.WriteAsync("LoginFailed", SecurityAuditOutcome.Failure, userId: user?.Id, clientIp: clientIp, ct: ct);
            return new(false, false, null, null);
        }

        var universities = await db.Universities
            .AsNoTracking()
            .Where(u => u.IsActive)
            .Select(u => new { u.Id, u.AllowedDomains })
            .ToListAsync(ct);

        var university = universities.FirstOrDefault(u => email.MatchesAllowedDomains(u.AllowedDomains));
        if (university is null)
        {
            return new(false, false, null, null);
        }

        var profile = await txRunner.ExecuteAsync(
            university.Id,
            innerCt => db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(sp => sp.UserId == user.Id, innerCt),
            ct);

        if (profile is null)
        {
            return new(false, false, null, null);
        }

        var (accessToken, expiresAt) = jwtProvider.CreateAccessToken(user.Id, profile.UniversityId, user.EmailVerified, user.Role);
        var (rawRefresh, _) = await refreshTokenStore.IssueAsync(user.Id, profile.UniversityId, ct);

        return new(true, false, new AuthSessionResponse(accessToken, expiresAt, AuthTokenHelper.ToCurrentUserResponse(user, profile)), rawRefresh);
    }
}
