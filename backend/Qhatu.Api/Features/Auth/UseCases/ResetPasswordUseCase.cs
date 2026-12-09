using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Caching;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de restablecimiento de contraseña y revocación global de sesiones.</summary>
public interface IResetPasswordUseCase
{
    /// <summary>Valida el token, actualiza el hash Argon2id y revoca sesiones en Redis.</summary>
    Task ExecuteAsync(ResetPasswordRequest request, CancellationToken ct);
}

/// <inheritdoc cref="IResetPasswordUseCase" />
public sealed class ResetPasswordUseCase(
    QhatuDbContext db,
    IPasswordHasher passwordHasher,
    IRefreshTokenStore refreshTokenStore) : IResetPasswordUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var tokenHash = AuthTokenHelper.HashSha256(request.Token.Trim());
        var now = DateTimeOffset.UtcNow;

        var token = await db.VerificationTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.TokenType == TokenType.PasswordReset, ct)
            ?? throw new DomainException("INVALID_RESET_TOKEN", "El token de restablecimiento no es válido.");

        token.Consume(now);
        token.User.PasswordHash = await passwordHasher.HashAsync(request.NewPassword, ct);

        await db.SaveChangesAsync(ct);
        await refreshTokenStore.RevokeAllForUserAsync(token.UserId, ct);
    }
}
