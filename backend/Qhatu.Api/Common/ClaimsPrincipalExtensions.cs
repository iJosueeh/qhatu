using System.Security.Claims;
using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Common;

/// <summary>Identidad mínima del estudiante autenticado extraída del JWT.</summary>
public readonly record struct AuthenticatedStudentContext(Guid UserId, Guid UniversityId);

/// <summary>Extensiones para extraer claims estándar de Qhatu desde <see cref="ClaimsPrincipal"/>.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Intenta extraer <c>sub</c> y <c>university_id</c> válidos en un solo paso.</summary>
    public static bool TryGetStudentContext(this ClaimsPrincipal user, out AuthenticatedStudentContext context)
    {
        var userId = user.GetUserId();
        var universityId = user.GetUniversityId();
        if (userId is null || universityId is null)
        {
            context = default;
            return false;
        }

        context = new AuthenticatedStudentContext(userId.Value, universityId.Value);
        return true;
    }

    /// <summary>Obtiene el identificador de usuario (`sub`) si es un UUID válido.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    /// <summary>Obtiene el identificador de universidad (`university_id`) si es un UUID válido.</summary>
    public static Guid? GetUniversityId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("university_id");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    /// <summary>Indica si el usuario tiene el correo institucional verificado.</summary>
    public static bool IsEmailVerified(this ClaimsPrincipal user) =>
        string.Equals(user.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>Obtiene el rol del usuario autenticado.</summary>
    public static UserRole? GetRole(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("role") ?? user.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role) ? role : null;
    }
}
