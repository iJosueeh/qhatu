namespace Qhatu.Api.Infrastructure.Data;

/// <summary>Provee el identificador de universidad tenant activo para RLS en PostgreSQL.</summary>
public interface ITenantContext
{
    /// <summary>Identificador de la universidad tenant actual, o null si aún no se ha resuelto.</summary>
    Guid? UniversityId { get; }

    /// <summary>Establece temporalmente el tenant activo (útil en flujos anónimos o pruebas).</summary>
    IDisposable BeginScope(Guid universityId);
}
