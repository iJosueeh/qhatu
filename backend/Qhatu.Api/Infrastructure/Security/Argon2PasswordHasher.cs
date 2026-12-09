using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace Qhatu.Api.Infrastructure.Security;

/// <summary>Seam de hashing de contraseñas (Argon2id con regulación de concurrencia).</summary>
public interface IPasswordHasher
{
    /// <summary>Genera un hash Argon2id seguro para la contraseña en claro.</summary>
    Task<string> HashAsync(string password, CancellationToken ct);

    /// <summary>Verifica una contraseña en claro contra un hash Argon2id almacenado.</summary>
    Task<bool> VerifyAsync(string password, string storedHash, CancellationToken ct);
}

/// <summary>
/// Implementación Argon2id (`m = 19456 KiB` [19 MiB], `t = 2`, `p = 1`) regulada con `SemaphoreSlim(4)`
/// para evitar OOM en contenedores de 512 MB RAM bajo picos de login.
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int MemorySizeKiB = 19_456;
    private const int Iterations = 2;
    private const int DegreeOfParallelism = 1;
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;

    private static readonly SemaphoreSlim ConcurrencyGate = new(4, 4);

    /// <inheritdoc />
    public async Task<string> HashAsync(string password, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        await ConcurrencyGate.WaitAsync(ct);
        try
        {
            var hash = await Task.Run(() => ComputeHash(password, salt), ct);
            return $"$argon2id$v=19$m={MemorySizeKiB},t={Iterations},p={DegreeOfParallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }
        finally
        {
            ConcurrencyGate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> VerifyAsync(string password, string storedHash, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var parts = storedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts[0] != "argon2id")
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[3]);
            expectedHash = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return false;
        }

        await ConcurrencyGate.WaitAsync(ct);
        try
        {
            var actualHash = await Task.Run(() => ComputeHash(password, salt), ct);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        finally
        {
            ConcurrencyGate.Release();
        }
    }

    private static byte[] ComputeHash(string password, byte[] salt)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = DegreeOfParallelism,
            MemorySize = MemorySizeKiB,
            Iterations = Iterations
        };
        return argon2.GetBytes(HashSizeBytes);
    }
}
