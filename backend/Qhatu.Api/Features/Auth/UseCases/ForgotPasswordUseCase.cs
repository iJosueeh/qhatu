using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Email;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de solicitud de restablecimiento de contraseña (anti-enumeración).</summary>
public interface IForgotPasswordUseCase
{
    /// <summary>Genera y envía un token de recuperación si la cuenta está activa.</summary>
    Task ExecuteAsync(ForgotPasswordRequest request, string? clientIp, CancellationToken ct);
}

/// <inheritdoc cref="IForgotPasswordUseCase" />
public sealed class ForgotPasswordUseCase(
    QhatuDbContext db,
    IEmailSender emailSender,
    ISecurityAuditWriter auditWriter) : IForgotPasswordUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(ForgotPasswordRequest request, string? clientIp, CancellationToken ct)
    {
        var email = new InstitutionalEmail(request.InstitutionalEmail);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.InstitutionalEmail == email && u.IsActive, ct);
        if (user is null)
        {
            return;
        }

        var (rawToken, tokenHash) = AuthTokenHelper.CreateOpaqueTokenWithSha256();
        var now = DateTimeOffset.UtcNow;

        db.VerificationTokens.Add(new VerificationToken
        {
            UserId = user.Id,
            TokenType = TokenType.PasswordReset,
            TokenHash = tokenHash,
            ExpiresAt = now.AddHours(1),
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await auditWriter.WriteAsync("PasswordResetRequested", SecurityAuditOutcome.Success, userId: user.Id, clientIp: clientIp, ct: ct);
        await emailSender.SendPasswordResetAsync(email.Value, rawToken, ct);
    }
}
