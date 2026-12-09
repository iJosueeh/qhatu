using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Qhatu.Api.Common.Security;
using Qhatu.Api.Options;
using StackExchange.Redis;

namespace Qhatu.Api.Infrastructure.Caching;

/// <summary>Resultado de validar/rotar un Refresh Token en Redis.</summary>
public sealed record RefreshTokenRotationResult(
    bool IsValid,
    bool ReuseDetected,
    Guid UserId,
    Guid UniversityId,
    Guid FamilyId,
    string? NewRawToken);

/// <summary>Almacén distribuido de familias de Refresh Tokens con rotación y detección de reuso.</summary>
public interface IRefreshTokenStore
{
    /// <summary>Crea una nueva familia de sesión y retorna el Refresh Token opaco en claro.</summary>
    Task<(string RawToken, Guid FamilyId)> IssueAsync(Guid userId, Guid universityId, CancellationToken ct);

    /// <summary>Rota un Refresh Token existente; si detecta reuso, revoca toda la familia.</summary>
    Task<RefreshTokenRotationResult> RotateAsync(string rawToken, CancellationToken ct);

    /// <summary>Revoca una familia específica (logout).</summary>
    Task RevokeByTokenAsync(string rawToken, CancellationToken ct);

    /// <summary>Revoca todas las sesiones activas de un usuario (reset password / ARCO delete).</summary>
    Task RevokeAllForUserAsync(Guid userId, CancellationToken ct);
}

/// <summary>Implementación Redis / Upstash de <see cref="IRefreshTokenStore"/> con HMAC-SHA256.</summary>
public sealed class RedisRefreshTokenStore(
    IConnectionMultiplexer redis,
    IOptions<CryptoOptions> cryptoOptions,
    IOptions<JwtOptions> jwtOptions) : IRefreshTokenStore
{
    private readonly CryptoOptions _crypto = cryptoOptions.Value;
    private readonly TimeSpan _ttl = TimeSpan.FromDays(jwtOptions.Value.RefreshTokenDays);

    /// <inheritdoc />
    public async Task<(string RawToken, Guid FamilyId)> IssueAsync(Guid userId, Guid universityId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var familyId = Guid.CreateVersion7();
        var rawToken = GenerateOpaqueToken();
        var tokenHash = ComputeTokenHash(rawToken, _crypto.RefreshTokenPepper);

        var entry = new RefreshEntry(userId, universityId, familyId, IsUsed: false);
        var json = JsonSerializer.Serialize(entry);

        await db.StringSetAsync(TokenKey(tokenHash), json, _ttl);
        await db.SetAddAsync(UserFamiliesKey(userId), familyId.ToString());
        await db.KeyExpireAsync(UserFamiliesKey(userId), _ttl);
        await db.SetAddAsync(FamilyTokensKey(familyId), tokenHash);
        await db.KeyExpireAsync(FamilyTokensKey(familyId), _ttl);

        return (rawToken, familyId);
    }

    /// <inheritdoc />
    public async Task<RefreshTokenRotationResult> RotateAsync(string rawToken, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return new(false, false, Guid.Empty, Guid.Empty, Guid.Empty, null);
        }

        var db = redis.GetDatabase();
        var (tokenHash, rawValue) = await FindTokenAsync(db, rawToken);
        if (tokenHash is null || rawValue.IsNullOrEmpty)
        {
            return new(false, false, Guid.Empty, Guid.Empty, Guid.Empty, null);
        }

        var entry = JsonSerializer.Deserialize<RefreshEntry>(rawValue.ToString());
        if (entry is null)
        {
            return new(false, false, Guid.Empty, Guid.Empty, Guid.Empty, null);
        }

        var revokedFlag = await db.StringGetAsync(FamilyRevokedKey(entry.FamilyId));
        if (!revokedFlag.IsNullOrEmpty)
        {
            return new(false, true, entry.UserId, entry.UniversityId, entry.FamilyId, null);
        }

        if (entry.IsUsed)
        {
            await RevokeFamilyAsync(db, entry.FamilyId);
            return new(false, true, entry.UserId, entry.UniversityId, entry.FamilyId, null);
        }

        // Marcar el token actual como usado (ventana breve para detectar reuso)
        var usedJson = JsonSerializer.Serialize(entry with { IsUsed = true });
        await db.StringSetAsync(TokenKey(tokenHash), usedJson, _ttl);

        // Emitir el siguiente token dentro de la misma familia
        var newRawToken = GenerateOpaqueToken();
        var newHash = ComputeTokenHash(newRawToken, _crypto.RefreshTokenPepper);
        var newEntry = new RefreshEntry(entry.UserId, entry.UniversityId, entry.FamilyId, IsUsed: false);

        await db.StringSetAsync(TokenKey(newHash), JsonSerializer.Serialize(newEntry), _ttl);
        await db.SetAddAsync(FamilyTokensKey(entry.FamilyId), newHash);
        await db.KeyExpireAsync(FamilyTokensKey(entry.FamilyId), _ttl);

        return new(true, false, entry.UserId, entry.UniversityId, entry.FamilyId, newRawToken);
    }

    /// <inheritdoc />
    public async Task RevokeByTokenAsync(string rawToken, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return;
        }

        var db = redis.GetDatabase();
        var (_, rawValue) = await FindTokenAsync(db, rawToken);
        if (rawValue.IsNullOrEmpty)
        {
            return;
        }

        var entry = JsonSerializer.Deserialize<RefreshEntry>(rawValue.ToString());
        if (entry is not null)
        {
            await RevokeFamilyAsync(db, entry.FamilyId);
        }
    }

    /// <inheritdoc />
    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var members = await db.SetMembersAsync(UserFamiliesKey(userId));
        foreach (var member in members)
        {
            if (Guid.TryParse(member.ToString(), out var familyId))
            {
                await RevokeFamilyAsync(db, familyId);
            }
        }

        await db.KeyDeleteAsync(UserFamiliesKey(userId));
    }

    private async Task RevokeFamilyAsync(IDatabase db, Guid familyId)
    {
        await db.StringSetAsync(FamilyRevokedKey(familyId), "1", _ttl);
        var hashes = await db.SetMembersAsync(FamilyTokensKey(familyId));
        foreach (var hash in hashes)
        {
            await db.KeyDeleteAsync(TokenKey(hash.ToString()));
        }

        await db.KeyDeleteAsync(FamilyTokensKey(familyId));
    }

    private async Task<(string? Hash, RedisValue Value)> FindTokenAsync(IDatabase db, string rawToken)
    {
        var currentHash = ComputeTokenHash(rawToken, _crypto.RefreshTokenPepper);
        var value = await db.StringGetAsync(TokenKey(currentHash));
        if (!value.IsNullOrEmpty)
        {
            return (currentHash, value);
        }

        if (!string.IsNullOrWhiteSpace(_crypto.PreviousRefreshTokenPepper))
        {
            var prevHash = ComputeTokenHash(rawToken, _crypto.PreviousRefreshTokenPepper);
            var prevValue = await db.StringGetAsync(TokenKey(prevHash));
            if (!prevValue.IsNullOrEmpty)
            {
                return (prevHash, prevValue);
            }
        }

        return (null, RedisValue.Null);
    }

    private static string GenerateOpaqueToken() =>
        OpaqueTokenGenerator.GenerateUrlSafeToken();

    private static string ComputeTokenHash(string rawToken, string pepper) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(pepper),
            Encoding.UTF8.GetBytes(rawToken)));

    private static string TokenKey(string hash) => $"rt:tok:{hash}";
    private static string FamilyTokensKey(Guid familyId) => $"rt:fam:{familyId}:tokens";
    private static string FamilyRevokedKey(Guid familyId) => $"rt:fam:{familyId}:revoked";
    private static string UserFamiliesKey(Guid userId) => $"rt:usr:{userId}:families";

    private sealed record RefreshEntry(Guid UserId, Guid UniversityId, Guid FamilyId, bool IsUsed);
}
