using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Infrastructure.Security;
using Qhatu.Api.Infrastructure.Storage;
using Qhatu.Api.Options;

namespace Qhatu.Tests.Unit;

public sealed class SecurityCryptoTests
{
    [Fact]
    public async Task Argon2PasswordHasher_ShouldHashAndVerifyCorrectly()
    {
        var hasher = new Argon2PasswordHasher();
        var hash = await hasher.HashAsync("Qhatu#2026!", CancellationToken.None);

        hash.Should().StartWith("$argon2id$v=19$m=19456,t=2,p=1$");
        (await hasher.VerifyAsync("Qhatu#2026!", hash, CancellationToken.None)).Should().BeTrue();
        (await hasher.VerifyAsync("WrongPassword", hash, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public void OtpCryptoService_ShouldSupportHmacAesAndKeyRotation()
    {
        var initialOptions = Microsoft.Extensions.Options.Options.Create(new CryptoOptions
        {
            RefreshTokenPepper = "refresh-pepper-0123456789abcdef0123456789",
            OtpPepper = "otp-pepper-v1-0123456789abcdef0123456789",
            CurrentAesKey = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=",
            AuditIpPepper = "audit-pepper-0123456789abcdef0123456789"
        });

        var svcV1 = new OtpCryptoService(initialOptions);
        var appointmentId = Guid.CreateVersion7();
        var otp = svcV1.GenerateOtpCode();
        otp.Should().HaveLength(6);

        var hash = svcV1.HashOtp(otp, appointmentId);
        var ciphertext = svcV1.EncryptOtp(otp);

        // Rotar pepper y llave AES manteniendo Previous*
        var rotatedOptions = Microsoft.Extensions.Options.Options.Create(new CryptoOptions
        {
            RefreshTokenPepper = "refresh-pepper-0123456789abcdef0123456789",
            OtpPepper = "otp-pepper-v2-0123456789abcdef0123456789",
            PreviousOtpPepper = "otp-pepper-v1-0123456789abcdef0123456789",
            CurrentAesKey = "ZmVkY2JhOTg3NjU0MzIxMGZlZGNiYTk4NzY1NDMyMTA=",
            PreviousAesKey = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=",
            AuditIpPepper = "audit-pepper-0123456789abcdef0123456789"
        });

        var svcV2 = new OtpCryptoService(rotatedOptions);
        svcV2.VerifyOtp(otp, appointmentId, hash).Should().BeTrue();
        svcV2.DecryptOtp(ciphertext).Should().Be(otp);
    }

    [Fact]
    public void JwtProvider_ShouldEmbedKidAndRequiredClaims()
    {
        var jwtOptions = Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = "https://qhatu.local",
            Audience = "qhatu-web",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7,
            SigningKeys =
            [
                new JwtSigningKeyOptions
                {
                    KeyId = "k-test-1",
                    Secret = "super-secret-signing-key-32-bytes-minimum!",
                    IsCurrent = true
                }
            ]
        });

        var provider = new JwtProvider(jwtOptions);
        var userId = Guid.CreateVersion7();
        var univId = Guid.CreateVersion7();

        var (token, _) = provider.CreateAccessToken(userId, univId, emailVerified: true, UserRole.Student);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        parsed.Header.Kid.Should().Be("k-test-1");
        parsed.Claims.First(c => c.Type == "sub").Value.Should().Be(userId.ToString());
        parsed.Claims.First(c => c.Type == "university_id").Value.Should().Be(univId.ToString());
        parsed.Claims.First(c => c.Type == "email_verified").Value.Should().Be("true");
        parsed.Claims.First(c => c.Type == "role").Value.Should().Be("Student");
    }

    [Fact]
    public void R2MagicBytes_ShouldAcceptImagesAndRejectHtmlSpoofing()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        byte[] webp = [0x52, 0x49, 0x46, 0x46, 0x00, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50];
        byte[] htmlSpoof = "<html><script>alert(1)</script>"u8.ToArray();

        R2ObjectStorage.IsValidImageMagicBytes(jpeg).Should().BeTrue();
        R2ObjectStorage.IsValidImageMagicBytes(png).Should().BeTrue();
        R2ObjectStorage.IsValidImageMagicBytes(webp).Should().BeTrue();
        R2ObjectStorage.IsValidImageMagicBytes(htmlSpoof).Should().BeFalse();
    }
}
