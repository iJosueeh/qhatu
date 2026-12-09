namespace Qhatu.Api.Domain.Exceptions;

/// <summary>Excepción base de reglas de dominio (HTTP 400 por defecto).</summary>
public class DomainException(string errorCode, string message) : Exception(message)
{
    /// <summary>Código estable de error para contratos RFC 9457.</summary>
    public string ErrorCode { get; } = errorCode;
}

/// <summary>Violación de regla de negocio/validación semántica (HTTP 422).</summary>
public sealed class ValidationDomainException(string errorCode, string message)
    : DomainException(errorCode, message);

/// <summary>Conflicto de estado o concurrencia de negocio (HTTP 409).</summary>
public sealed class ConflictException(string errorCode, string message)
    : DomainException(errorCode, message);

/// <summary>Acceso o acción prohibida por política o propiedad (HTTP 403).</summary>
public sealed class ForbiddenException(string errorCode, string message)
    : DomainException(errorCode, message);

/// <summary>Recurso no encontrado o fuera de alcance del tenant (HTTP 404).</summary>
public sealed class NotFoundException(string errorCode, string message)
    : DomainException(errorCode, message);

/// <summary>Fallo en servicio externo como R2 o Resend (HTTP 502).</summary>
public sealed class ExternalServiceException(string errorCode, string message)
    : DomainException(errorCode, message);
