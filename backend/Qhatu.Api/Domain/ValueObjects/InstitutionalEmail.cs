using System.Net.Mail;
using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Domain.ValueObjects;

/// <summary>Correo institucional normalizado (trim + minúsculas) con extracción de dominio.</summary>
public readonly record struct InstitutionalEmail
{
    /// <summary>Dirección de correo normalizada.</summary>
    public string Value { get; }

    /// <summary>Dominio extraído del correo institucional (ej. `utp.edu.pe`).</summary>
    public string Domain => Value[(Value.IndexOf('@') + 1)..];

    /// <summary>Construye y valida un correo institucional.</summary>
    public InstitutionalEmail(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException("INVALID_EMAIL", "El correo institucional es obligatorio.");
        }

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > 180 || !MailAddress.TryCreate(normalized, out var parsed) || parsed.Address != normalized)
        {
            throw new ValidationDomainException("INVALID_EMAIL", "El formato del correo institucional no es válido.");
        }

        Value = normalized;
    }

    /// <summary>Verifica si el dominio pertenece a la lista de dominios permitidos.</summary>
    public bool MatchesAllowedDomains(IEnumerable<string> allowedDomains)
    {
        var domain = Domain;
        return allowedDomains.Any(d => string.Equals(d.Trim(), domain, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public override string ToString() => Value;
}
