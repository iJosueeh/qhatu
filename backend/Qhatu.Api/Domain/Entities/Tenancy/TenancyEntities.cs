namespace Qhatu.Api.Domain.Entities.Tenancy;

/// <summary>Universidad habilitada como tenant lógico en la plataforma.</summary>
public sealed class University
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Nombre completo de la universidad.</summary>
    public required string Name { get; set; }

    /// <summary>Acrónimo único (ej. UTP).</summary>
    public required string Acronym { get; set; }

    /// <summary>Dominios de correo institucional permitidos (ej. ["utp.edu.pe"]).</summary>
    public List<string> AllowedDomains { get; set; } = [];

    /// <summary>Indica si la universidad está activa en la fase actual.</summary>
    public bool IsActive { get; set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Sedes pertenecientes a la universidad.</summary>
    public ICollection<Campus> Campuses { get; } = [];
}

/// <summary>Sede física perteneciente a una universidad.</summary>
public sealed class Campus
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Identificador de la universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Nombre de la sede (ej. Lima Centro).</summary>
    public required string Name { get; set; }

    /// <summary>Dirección física de la sede.</summary>
    public required string Address { get; set; }

    /// <summary>Indica si la sede está activa.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Universidad a la que pertenece la sede.</summary>
    public University University { get; set; } = null!;

    /// <summary>Puntos de encuentro configurados en esta sede.</summary>
    public ICollection<MeetingPoint> MeetingPoints { get; } = [];
}

/// <summary>Punto de encuentro seguro dentro de un campus universitario.</summary>
public sealed class MeetingPoint
{
    /// <summary>Identificador único (UUIDv7).</summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Identificador de la universidad tenant.</summary>
    public Guid UniversityId { get; set; }

    /// <summary>Identificador de la sede.</summary>
    public Guid CampusId { get; set; }

    /// <summary>Código corto único por sede (ej. LC-BIB).</summary>
    public required string Code { get; set; }

    /// <summary>Nombre descriptivo del punto de encuentro.</summary>
    public required string Name { get; set; }

    /// <summary>Referencia física para ubicar el punto.</summary>
    public required string Reference { get; set; }

    /// <summary>Indica si el punto de encuentro está activo.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Sede a la que pertenece el punto de encuentro.</summary>
    public Campus Campus { get; set; } = null!;
}
