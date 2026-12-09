using System.Security.Cryptography;
using System.Text;

namespace Qhatu.Api.Common.Security;

/// <summary>Generador centralizado de tokens opacos CSPRNG y hashes SHA-256.</summary>
public static class OpaqueTokenGenerator
{
    /// <summary>Genera un token opaco URL-safe de 256 bits mediante CSPRNG.</summary>
    public static string GenerateUrlSafeToken(int byteLength = 32) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteLength))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    /// <summary>Genera un token opaco junto con su hash SHA-256 hexadecimal (64 chars).</summary>
    public static (string RawToken, string TokenHash) GenerateWithSha256(int byteLength = 32)
    {
        var raw = GenerateUrlSafeToken(byteLength);
        return (raw, HashSha256(raw));
    }

    /// <summary>Calcula el hash SHA-256 hexadecimal en minúsculas.</summary>
    public static string HashSha256(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
