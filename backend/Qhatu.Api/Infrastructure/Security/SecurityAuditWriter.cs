using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Options;

namespace Qhatu.Api.Infrastructure.Security;

/// <summary>Escritor append-only de eventos de auditoría de seguridad sin PII cruda.</summary>
public interface ISecurityAuditWriter
{
    /// <summary>Registra un evento de auditoría en `security_audit_logs`.</summary>
    Task WriteAsync(
        string eventType,
        SecurityAuditOutcome outcome,
        Guid? universityId = null,
        Guid? userId = null,
        string? resourceType = null,
        Guid? resourceId = null,
        string? clientIp = null,
        string? metadataJson = null,
        CancellationToken ct = default);
}

/// <summary>Implementación de <see cref="ISecurityAuditWriter"/> con seudonimización HMAC-SHA256 de IP.</summary>
public sealed class SecurityAuditWriter(
    QhatuDbContext db,
    IOptions<CryptoOptions> cryptoOptions) : ISecurityAuditWriter
{
    private readonly CryptoOptions _crypto = cryptoOptions.Value;

    /// <inheritdoc />
    public async Task WriteAsync(
        string eventType,
        SecurityAuditOutcome outcome,
        Guid? universityId = null,
        Guid? userId = null,
        string? resourceType = null,
        Guid? resourceId = null,
        string? clientIp = null,
        string? metadataJson = null,
        CancellationToken ct = default)
    {
        var entry = new SecurityAuditLog
        {
            UniversityId = universityId,
            UserId = userId,
            EventType = eventType,
            Outcome = outcome,
            ResourceType = resourceType,
            ResourceId = resourceId,
            IpHash = string.IsNullOrWhiteSpace(clientIp) ? null : HashIp(clientIp),
            Metadata = metadataJson
        };

        db.SecurityAuditLogs.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    private string HashIp(string ip)
    {
        var key = Encoding.UTF8.GetBytes(_crypto.AuditIpPepper);
        var data = Encoding.UTF8.GetBytes(ip.Trim());
        return Convert.ToHexStringLower(HMACSHA256.HashData(key, data));
    }
}
