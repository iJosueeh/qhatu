using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Qhatu.Api.Options;

namespace Qhatu.Api.Infrastructure.Security;

/// <summary>Servicio criptográfico para hashing HMAC-SHA256 y cifrado AES-256-GCM de OTPs.</summary>
public interface IOtpCryptoService
{
    /// <summary>Genera un código OTP numérico de 6 dígitos mediante CSPRNG.</summary>
    string GenerateOtpCode();

    /// <summary>Calcula el HMAC-SHA256 hexadecimal (64 chars) del OTP vinculado al appointmentId.</summary>
    string HashOtp(string otp, Guid appointmentId);

    /// <summary>Verifica el OTP en tiempo constante soportando rotación de pepper.</summary>
    bool VerifyOtp(string otp, Guid appointmentId, string storedHash);

    /// <summary>Cifra el OTP con AES-256-GCM (`v1:{nonce}:{ciphertext}:{tag}`).</summary>
    string EncryptOtp(string otp);

    /// <summary>Descifra el OTP soportando rotación de llaves AES.</summary>
    string DecryptOtp(string ciphertextPayload);
}

/// <summary>Implementación de <see cref="IOtpCryptoService"/> con rotación sin downtime.</summary>
public sealed class OtpCryptoService(IOptions<CryptoOptions> options) : IOtpCryptoService
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly CryptoOptions _options = options.Value;

    /// <inheritdoc />
    public string GenerateOtpCode() =>
        RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString("D6");

    /// <inheritdoc />
    public string HashOtp(string otp, Guid appointmentId) =>
        ComputeHmacHex($"{otp}:{appointmentId}", _options.OtpPepper);

    /// <inheritdoc />
    public bool VerifyOtp(string otp, Guid appointmentId, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(otp) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(storedHash);
        var currentBytes = Encoding.UTF8.GetBytes(ComputeHmacHex($"{otp}:{appointmentId}", _options.OtpPepper));
        if (currentBytes.Length == expectedBytes.Length && CryptographicOperations.FixedTimeEquals(currentBytes, expectedBytes))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(_options.PreviousOtpPepper))
        {
            var prevBytes = Encoding.UTF8.GetBytes(ComputeHmacHex($"{otp}:{appointmentId}", _options.PreviousOtpPepper));
            return prevBytes.Length == expectedBytes.Length && CryptographicOperations.FixedTimeEquals(prevBytes, expectedBytes);
        }

        return false;
    }

    /// <inheritdoc />
    public string EncryptOtp(string otp)
    {
        var key = DecodeAesKey(_options.CurrentAesKey);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plaintext = Encoding.UTF8.GetBytes(otp);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        return $"v1:{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(ciphertext)}:{Convert.ToBase64String(tag)}";
    }

    /// <inheritdoc />
    public string DecryptOtp(string ciphertextPayload)
    {
        var parts = ciphertextPayload.Split(':');
        if (parts.Length != 4)
        {
            throw new CryptographicException("Formato de OTP cifrado inválido.");
        }

        var nonce = Convert.FromBase64String(parts[1]);
        var ciphertext = Convert.FromBase64String(parts[2]);
        var tag = Convert.FromBase64String(parts[3]);
        var plaintext = new byte[ciphertext.Length];

        var currentKey = DecodeAesKey(_options.CurrentAesKey);
        try
        {
            using var aes = new AesGcm(currentKey, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return Encoding.UTF8.GetString(plaintext);
        }
        catch (AuthenticationTagMismatchException) when (!string.IsNullOrWhiteSpace(_options.PreviousAesKey))
        {
            var previousKey = DecodeAesKey(_options.PreviousAesKey);
            using var aes = new AesGcm(previousKey, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return Encoding.UTF8.GetString(plaintext);
        }
    }

    private static string ComputeHmacHex(string input, string pepper)
    {
        var keyBytes = Encoding.UTF8.GetBytes(pepper);
        var inputBytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexStringLower(HMACSHA256.HashData(keyBytes, inputBytes));
    }

    private static byte[] DecodeAesKey(string keyBase64OrRaw)
    {
        try
        {
            var decoded = Convert.FromBase64String(keyBase64OrRaw);
            if (decoded.Length == 32)
            {
                return decoded;
            }
        }
        catch (FormatException)
        {
            // Fallback a derivación SHA-256 si se proveyó texto plano en desarrollo
        }

        return SHA256.HashData(Encoding.UTF8.GetBytes(keyBase64OrRaw));
    }
}
