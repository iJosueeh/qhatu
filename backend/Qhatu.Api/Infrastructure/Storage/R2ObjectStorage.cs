using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Options;

namespace Qhatu.Api.Infrastructure.Storage;

/// <summary>Resultado de generar una Presigned URL de subida directa a Cloudflare R2.</summary>
public sealed record PresignedUploadResult(
    string UploadUrl,
    string R2ObjectKey,
    string PublicUrl,
    DateTimeOffset ExpiresAt);

/// <summary>Seam de almacenamiento de objetos multimedia (Cloudflare R2).</summary>
public interface IObjectStorage
{
    /// <summary>Genera una URL prefirmada PUT (TTL 5 min) para subida directa desde el cliente.</summary>
    PresignedUploadResult CreatePresignedUploadUrl(
        Guid universityId,
        Guid productId,
        string contentType);

    /// <summary>Verifica existencia, tamaño (&lt;= 5 MB) y magic bytes reales; borra el objeto si es inválido.</summary>
    Task ValidateUploadedImageAsync(string objectKey, CancellationToken ct);

    /// <summary>Elimina un objeto del bucket R2.</summary>
    Task DeleteObjectAsync(string objectKey, CancellationToken ct);
}

/// <summary>Adaptador Cloudflare R2 basado en <see cref="IAmazonS3"/>.</summary>
public sealed class R2ObjectStorage : IObjectStorage, IDisposable
{
    /// <summary>Tamaño máximo permitido por imagen (5 MB).</summary>
    public const long MaxFileSizeBytes = 5_242_880;

    private static readonly Dictionary<string, string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = "jpg",
        ["image/png"] = "png",
        ["image/webp"] = "webp"
    };

    private readonly R2Options _options;
    private readonly AmazonS3Client _s3;

    /// <summary>Inicializa el cliente S3 apuntando al endpoint R2.</summary>
    public R2ObjectStorage(IOptions<R2Options> options)
    {
        _options = options.Value;
        var credentials = new BasicAWSCredentials(_options.AccessKeyId, _options.SecretAccessKey);
        var config = new AmazonS3Config
        {
            ServiceURL = $"https://{_options.AccountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true
        };
        _s3 = new AmazonS3Client(credentials, config);
    }

    /// <inheritdoc />
    public PresignedUploadResult CreatePresignedUploadUrl(Guid universityId, Guid productId, string contentType)
    {
        if (!AllowedContentTypes.TryGetValue(contentType, out var ext))
        {
            throw new ValidationDomainException("INVALID_IMAGE_CONTENT_TYPE", "Solo se permiten imágenes JPEG, PNG o WebP.");
        }

        var objectKey = $"products/{universityId}/{productId}/{Guid.CreateVersion7()}.{ext}";
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = expiresAt.UtcDateTime
        };

        var uploadUrl = _s3.GetPreSignedURL(request);
        var publicUrl = $"{_options.PublicBaseUrl.TrimEnd('/')}/{objectKey}";

        return new PresignedUploadResult(uploadUrl, objectKey, publicUrl, expiresAt);
    }

    /// <inheritdoc />
    public async Task ValidateUploadedImageAsync(string objectKey, CancellationToken ct)
    {
        try
        {
            var head = await _s3.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = _options.BucketName,
                Key = objectKey
            }, ct);

            if (head.ContentLength <= 0 || head.ContentLength > MaxFileSizeBytes)
            {
                await SafeDeleteAsync(objectKey, ct);
                throw new DomainException("INVALID_IMAGE_SIZE", "El archivo supera el tamaño máximo permitido de 5 MB.");
            }

            using var getResp = await _s3.GetObjectAsync(new GetObjectRequest
            {
                BucketName = _options.BucketName,
                Key = objectKey,
                ByteRange = new ByteRange(0, 15)
            }, ct);

            var header = new byte[16];
            var read = await getResp.ResponseStream.ReadAtLeastAsync(header, 12, throwOnEndOfStream: false, ct);
            if (!IsValidImageMagicBytes(header.AsSpan(0, read)))
            {
                await SafeDeleteAsync(objectKey, ct);
                throw new DomainException("INVALID_IMAGE_MAGIC_BYTES", "El contenido del archivo no corresponde a una imagen JPEG, PNG o WebP válida.");
            }
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new NotFoundException("IMAGE_NOT_UPLOADED", "La imagen aún no fue subida al almacenamiento.");
        }
        catch (AmazonS3Exception ex)
        {
            throw new ExternalServiceException("R2_UNAVAILABLE", $"Error al validar imagen en almacenamiento: {ex.ErrorCode}");
        }
    }

    /// <inheritdoc />
    public async Task DeleteObjectAsync(string objectKey, CancellationToken ct)
    {
        await _s3.DeleteObjectAsync(_options.BucketName, objectKey, ct);
    }

    private async Task SafeDeleteAsync(string objectKey, CancellationToken ct)
    {
        try
        {
            await _s3.DeleteObjectAsync(_options.BucketName, objectKey, ct);
        }
        catch
        {
            // No ocultar el error principal de validación
        }
    }

    /// <summary>Valida firmas binarias reales JPEG, PNG y WebP.</summary>
    public static bool IsValidImageMagicBytes(ReadOnlySpan<byte> bytes)
    {
        // JPEG: FF D8 FF
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return true;
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return true;
        }

        // WebP: RIFF....WEBP
        if (bytes.Length >= 12
            && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
        {
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public void Dispose() => _s3.Dispose();
}
