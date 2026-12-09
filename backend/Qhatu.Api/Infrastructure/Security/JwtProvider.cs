using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Options;

namespace Qhatu.Api.Infrastructure.Security;

/// <summary>Generador de Access Tokens JWT firmados con soporte de rotación por `kid`.</summary>
public interface IJwtProvider
{
    /// <summary>Emite un Access Token JWT y retorna su fecha de expiración UTC.</summary>
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(
        Guid userId,
        Guid universityId,
        bool emailVerified,
        UserRole role);
}

/// <summary>Implementación HS256 de <see cref="IJwtProvider"/>.</summary>
public sealed class JwtProvider(IOptions<JwtOptions> options) : IJwtProvider
{
    private readonly JwtOptions _options = options.Value;
    private readonly JwtSecurityTokenHandler _handler = new();

    /// <inheritdoc />
    public (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(
        Guid userId,
        Guid universityId,
        bool emailVerified,
        UserRole role)
    {
        var currentKey = _options.SigningKeys.First(k => k.IsCurrent);
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(currentKey.Secret))
        {
            KeyId = currentKey.KeyId
        };

        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new Claim[]
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("university_id", universityId.ToString()),
            new("email_verified", emailVerified ? "true" : "false"),
            new("role", role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString("N"))
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (_handler.WriteToken(token), expiresAt);
    }
}
