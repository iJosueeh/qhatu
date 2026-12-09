using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de verificación de correo institucional.</summary>
public interface IVerifyEmailUseCase
{
    /// <summary>Valida el token SHA-256 y marca el correo como verificado.</summary>
    Task ExecuteAsync(VerifyEmailRequest request, CancellationToken ct);
}

/// <inheritdoc cref="IVerifyEmailUseCase" />
public sealed class VerifyEmailUseCase(QhatuDbContext db) : IVerifyEmailUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var tokenHash = AuthTokenHelper.HashSha256(request.Token.Trim());
        var now = DateTimeOffset.UtcNow;

        var token = await db.VerificationTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(
                t => t.TokenHash == tokenHash && t.TokenType == TokenType.EmailVerification,
                ct)
            ?? throw new DomainException("INVALID_VERIFICATION_TOKEN", "El token de verificación no es válido.");

        token.Consume(now);
        token.User.EmailVerified = true;
        await db.SaveChangesAsync(ct);
    }
}
