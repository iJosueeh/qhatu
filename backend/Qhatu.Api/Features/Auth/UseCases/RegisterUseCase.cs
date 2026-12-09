using Microsoft.EntityFrameworkCore;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Email;
using Qhatu.Api.Infrastructure.Security;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de registro de estudiante universitario.</summary>
public interface IRegisterUseCase
{
    /// <summary>Registra al estudiante, crea su perfil y envía correo de verificación.</summary>
    Task<RegisterResponse> ExecuteAsync(RegisterRequest request, CancellationToken ct);
}

/// <inheritdoc cref="IRegisterUseCase" />
public sealed class RegisterUseCase(
    QhatuDbContext db,
    ITenantTransactionRunner txRunner,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRegisterUseCase
{
    /// <inheritdoc />
    public async Task<RegisterResponse> ExecuteAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = new InstitutionalEmail(request.InstitutionalEmail);
        var studentCode = new StudentCode(request.StudentCode);

        var universities = await db.Universities
            .AsNoTracking()
            .Where(u => u.IsActive)
            .Select(u => new { u.Id, u.AllowedDomains })
            .ToListAsync(ct);

        var matchedUniversity = universities.FirstOrDefault(u => email.MatchesAllowedDomains(u.AllowedDomains))
            ?? throw new ValidationDomainException(
                "INVALID_INSTITUTIONAL_DOMAIN",
                "Solo se permiten correos institucionales de universidades habilitadas.");

        var passwordHash = await passwordHasher.HashAsync(request.Password, ct);
        var (rawToken, tokenHash) = AuthTokenHelper.CreateOpaqueTokenWithSha256();
        var now = DateTimeOffset.UtcNow;

        var user = await txRunner.ExecuteAsync(matchedUniversity.Id, async innerCt =>
        {
            var campusExists = await db.Campuses
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.DefaultCampusId && c.UniversityId == matchedUniversity.Id && c.IsActive, innerCt);

            if (!campusExists)
            {
                throw new NotFoundException("CAMPUS_NOT_FOUND", "La sede seleccionada no existe o no está activa.");
            }

            var newUser = new User
            {
                InstitutionalEmail = email,
                EmailVerified = false,
                PasswordHash = passwordHash,
                Role = UserRole.Student,
                IsActive = true,
                PrivacyAcceptedAt = now,
                TermsVersion = request.TermsVersion.Trim(),
                CreatedAt = now
            };

            db.Users.Add(newUser);
            db.StudentProfiles.Add(new StudentProfile
            {
                UserId = newUser.Id,
                UniversityId = matchedUniversity.Id,
                StudentCode = studentCode,
                FullName = request.FullName.Trim(),
                Career = request.Career.Trim(),
                DefaultCampusId = request.DefaultCampusId
            });
            db.VerificationTokens.Add(new VerificationToken
            {
                UserId = newUser.Id,
                TokenType = TokenType.EmailVerification,
                TokenHash = tokenHash,
                ExpiresAt = now.AddHours(24),
                CreatedAt = now
            });

            await db.SaveChangesAsync(innerCt);
            return newUser;
        }, ct);

        await emailSender.SendEmailVerificationAsync(email.Value, rawToken, ct);
        return new RegisterResponse(user.Id, email.Value, user.EmailVerified, user.CreatedAt);
    }
}
