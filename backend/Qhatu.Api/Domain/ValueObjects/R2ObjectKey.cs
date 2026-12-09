using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Domain.ValueObjects;

/// <summary>Clave de objeto en Cloudflare R2 validada contra manipulación de prefijos.</summary>
public readonly record struct R2ObjectKey
{
    /// <summary>Clave de objeto en el bucket R2.</summary>
    public string Value { get; }

    /// <summary>Construye y valida una clave de objeto R2.</summary>
    public R2ObjectKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException("INVALID_R2_KEY", "La clave de objeto R2 es obligatoria.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 300 || trimmed.StartsWith('/') || trimmed.Contains("..", StringComparison.Ordinal))
        {
            throw new ValidationDomainException("INVALID_R2_KEY", "La clave de objeto R2 tiene un formato inválido.");
        }

        Value = trimmed;
    }

    /// <summary>Verifica que la clave pertenezca al prefijo del tenant y producto esperado.</summary>
    public bool BelongsToProduct(Guid universityId, Guid productId) =>
        Value.StartsWith($"products/{universityId}/{productId}/", StringComparison.Ordinal);

    /// <inheritdoc />
    public override string ToString() => Value;
}
