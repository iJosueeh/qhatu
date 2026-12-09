using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Domain.ValueObjects;

/// <summary>Código universitario de estudiante normalizado (trim + mayúsculas, máx. 30 caracteres).</summary>
public readonly record struct StudentCode
{
    /// <summary>Código normalizado.</summary>
    public string Value { get; }

    /// <summary>Construye y valida el código de estudiante.</summary>
    public StudentCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException("INVALID_STUDENT_CODE", "El código de estudiante es obligatorio.");
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length is < 4 or > 30)
        {
            throw new ValidationDomainException(
                "INVALID_STUDENT_CODE",
                "El código de estudiante debe tener entre 4 y 30 caracteres.");
        }

        Value = normalized;
    }

    /// <inheritdoc />
    public override string ToString() => Value;
}
